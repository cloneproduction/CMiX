// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Foundation.Networking.Sync.Workers;

// Writes the key of this peer and reads the stream tail, the snapshot position and, when asked,
// the peer list, once per interval. Then it reacts to what it found.
internal sealed class StoreCheck
{
    private readonly SyncRun _run;
    private readonly SyncState _state;
    private readonly PushPull _pushPull;
    private readonly string _peerId;
    private readonly Func<IReadOnlyDictionary<string, string>> _fields;
    private readonly Action<PeersListedEventArgs> _peersListed;

    // The reaction to the last check. A re-join can take longer than the peer key lives.
    private Task _reaction = Task.CompletedTask;

    // The highest position of an engine that the Studio pushed for while joined. A clock that went back gives no higher tail.
    private StreamPosition _pushedFor;

    public StoreCheck(SyncRun run, SyncState state, PushPull pushPull, string peerId,
        Func<IReadOnlyDictionary<string, string>> fields, Action<PeersListedEventArgs> peersListed)
    {
        _run = run;
        _state = state;
        _pushPull = pushPull;
        _peerId = peerId;
        _fields = fields;
        _peersListed = peersListed;
    }

    // Ends when the loop and its last reaction have ended. A cancel of the run is the normal end.
    public async Task RunAsync()
    {
        try
        {
            await CheckAsync().ConfigureAwait(false);
        }
        finally
        {
            await SyncRun.WaitForAsync(_reaction).ConfigureAwait(false);
        }
    }

    private async Task CheckAsync()
    {
        var ct = _run.Cts.Token;
        var store = _run.Store;
        var timings = _run.Timings;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await WritePeerAsync(store, timings.PeerTimeToLive).ConfigureAwait(false);
                // One reaction at a time. Until it ends, the loop only keeps the peer key alive.
                if (_reaction.IsCompleted)
                    await ReadAndReactAsync(store).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine(ex);
            }

            await _run.StoreCheckWake.WaitAsync(timings.StoreCheckInterval, ct).ConfigureAwait(false);
        }
    }

    // The time is known right after the write, so it stays true while a long reaction runs.
    private async Task WritePeerAsync(ISyncStore store, TimeSpan timeToLive)
    {
        var fields = _fields();
        var started = Stopwatch.GetTimestamp();
        try
        {
            await store.WritePeerAsync(_peerId, fields, timeToLive).ConfigureAwait(false);
        }
        catch (Exception)
        {
            _ = ShowResponseTimeAsync(null);
            throw;
        }

        _ = ShowResponseTimeAsync(Stopwatch.GetElapsedTime(started));
    }

    // The loop does not wait for it: a host that is busy must not delay the next write of the key.
    private async Task ShowResponseTimeAsync(TimeSpan? time)
    {
        try
        {
            await _run.DispatchAsync(() =>
            {
                // The connection can be lost since the write.
                if (_run.Store.IsConnected)
                    _state.ResponseTime = time;
                else
                    _state.ResponseTime = null;
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private async Task ReadAndReactAsync(ISyncStore store)
    {
        // The peers come first, so a healthy peer is never above the tail.
        var peers = _state.ListPeersEnabled ? await store.ListPeersAsync().ConfigureAwait(false) : null;
        var positions = await StorePositions.ReadAsync(store, _state).ConfigureAwait(false);
        _reaction = Task.Run(() => ReactAsync(positions, peers));
    }

    private async Task ReactAsync(StorePositions positions, IReadOnlyList<PeerInfo> peers)
    {
        var gap = false;
        var behindTail = false;
        var isWaitingOver = false;
        var isPeerAhead = false;
        await _run.DispatchAsync(() =>
        {
            if (!_state.IsJoined)
                _pushedFor = StreamPosition.Zero;

            behindTail = _state.IsJoined && positions.IsBehindTail(_state.LastAppliedId);
            // The tail of another store is the true one. Every other result only moves it up.
            if (positions.Tail > _state.TailId || behindTail)
                _state.TailId = positions.Tail;
            if (peers is not null)
                _state.ReplacePeers(peers);
            var isDifferent = _state.IsJoined && positions.IsDifferentFrom(_state.LastAppliedId);
            // The recovery sees the same gap, so the check skips while it runs.
            gap = isDifferent && !_run.IsRecovering;
            if (!isDifferent)
                ShowConnection();

            isWaitingOver = IsWaitingOver(positions);
            isPeerAhead = !isDifferent && IsPeerAhead(positions.Tail, peers);

            // The store lost the snapshot, for example after a restart. The writer makes a new one.
            if (_state.IsJoined && !isDifferent && positions.SnapshotID == StreamPosition.Zero)
                _run.Compactor?.Request();

            if (peers is not null)
                RaisePeersListed(new PeersListedEventArgs(peers, positions.Tail));
        }).ConfigureAwait(false);

        // A writer can have pushed since the last store check.
        if (_state.IsStoreOlder || _state.IsUpdateNeeded)
        {
            await JoinAfterVersionChangeAsync().ConfigureAwait(false);
            return;
        }

        if (isWaitingOver)
        {
            await _pushPull.JoinOrCheckAsync(_run).ConfigureAwait(false);
            return;
        }

        if (isPeerAhead)
        {
            await _pushPull.PushWhenJoinedAsync(_run).ConfigureAwait(false);
            // A push that failed left the joined state.
            if (_state.IsJoined)
                _pushedFor = HighestPositionOf(peers);
            return;
        }

        // On older data every peer keeps its project and leaves. After a gap only a writer leaves.
        if (!gap)
            return;

        if (_state.IsWriter || behindTail)
            await LeaveJoinedAsync().ConfigureAwait(false);
        else
            await _pushPull.RejoinAfterGapAsync(_run).ConfigureAwait(false);
    }

    // An error of a handler must not stop the store check. A handler of the state can have stopped the run.
    private void RaisePeersListed(PeersListedEventArgs e)
    {
        if (_run.HasEnded)
            return;

        try
        {
            _peersListed(e);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    // An engine that keeps its project on older data joins when the tail is above its position again: the user pushed or pulled.
    private bool IsWaitingOver(StorePositions positions)
    {
        if (!_run.AutoJoin || _state.IsWriter || _state.IsJoined)
            return false;
        if (_state.LastAppliedId == StreamPosition.Zero)
            return false;
        if (positions.Tail == StreamPosition.Zero)
            return false;

        return !positions.IsBehindTail(_state.LastAppliedId);
    }

    // An engine keeps a project that the store no longer holds. A pull of the Studio must reach it.
    private bool IsPeerAhead(StreamPosition tail, IReadOnlyList<PeerInfo> peers)
    {
        if (!_state.IsJoined || !_state.IsWriter)
            return false;
        if (peers is null || tail == StreamPosition.Zero)
            return false;

        var highest = HighestPositionOf(peers);
        // A push since the read can have given a position above the engine.
        return highest > tail && highest > _state.LastAppliedId && highest > _pushedFor;
    }

    // The entry of this peer can hold the position before a pull.
    private StreamPosition HighestPositionOf(IReadOnlyList<PeerInfo> peers)
    {
        var highest = StreamPosition.Zero;
        foreach (var peer in peers)
        {
            if (peer.PeerID == _peerId)
                continue;
            if (peer.LastAppliedId > highest)
                highest = peer.LastAppliedId;
        }

        return highest;
    }

    private async Task LeaveJoinedAsync()
    {
        await _pushPull.LeaveJoinedAsync(_run).ConfigureAwait(false);
        await _run.DispatchAsync(() =>
        {
            if (!_state.IsJoined)
                ShowConnection();
        }).ConfigureAwait(false);
    }

    // Runs on the dispatcher thread.
    private void ShowConnection()
    {
        if (_state.IsConnected || !_run.Store.IsConnected)
            return;

        _state.ShowConnected();
        _run.Compactor?.RetryIfFailed();
    }

    // The store held the data of another version. The peer joins or checks when that changed.
    private async Task JoinAfterVersionChangeAsync()
    {
        var protocol = await _run.Step(_run.Store.ReadSnapshotProtocolAsync()).ConfigureAwait(false);
        var data = SyncRules.DataOf(protocol);

        if (_state.IsStoreOlder && data == StoreData.Older)
            return;

        if (_state.IsUpdateNeeded)
        {
            if (data == StoreData.Newer)
                return;

            // A writer that needs an update never fills an empty store.
            if (data == StoreData.Empty && _state.IsWriter)
                return;

            // A reader keeps the flag until it joins, so the next check tries again.
            if (_state.IsWriter)
                await _run.DispatchAsync(_state.ClearUpdateNeeded).ConfigureAwait(false);
        }

        await _pushPull.JoinOrCheckAsync(_run).ConfigureAwait(false);
    }
}
