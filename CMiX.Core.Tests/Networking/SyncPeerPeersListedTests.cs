// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Collections.Specialized;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking;

// Each reading of the peers is one event, and each write of the peer key gives the response time. The dispatcher has its own thread.
public sealed class SyncPeerPeersListedTests : IDisposable
{
    private static readonly TimeSpan SlowWrite = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan SlowLimit = TimeSpan.FromMilliseconds(40);

    private readonly SingleThreadDispatcher _dispatcher = new();
    private readonly InMemorySyncStore _inner = new();
    private readonly WrappingSyncStore _store;
    private readonly SyncPeer _studio;
    private readonly ConcurrentQueue<PeersListedEventArgs> _readings = new();
    private readonly ConcurrentQueue<TimeSpan?> _responseTimes = new();

    public SyncPeerPeersListedTests()
    {
        _store = new WrappingSyncStore(_inner);
        _studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, _store);
        _studio.SetDispatcher(_dispatcher.Post);
        _studio.ListPeersEnabled = true;
        _studio.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SyncPeer.ResponseTime))
                _responseTimes.Enqueue(_studio.ResponseTime);
        };
    }

    public void Dispose()
    {
        _studio.Dispose();
        _dispatcher.Dispose();
    }

    private void RecordReadings() => _studio.PeersListed += (_, e) => _readings.Enqueue(e);

    // The store is empty, so the Studio pushes its project and joins.
    private async Task StartInSyncAsync()
    {
        _studio.Start(Options("Studio"));
        await WaitUntilAsync(() => _studio.IsInSync && _studio.ResponseTime is not null, detail: Detail);
    }

    private Task WaitForNextReadingAsync()
    {
        var count = _readings.Count;
        return WaitUntilAsync(() => _readings.Count > count, detail: Detail);
    }

    // The key of an engine that no test process holds. It lives longer than the test.
    private Task WriteEngineAsync(string peerId, StreamPosition position)
        => _inner.WritePeerAsync(peerId, PeerInfoFields.Of(peerId, "engine", position, null), TimeSpan.FromSeconds(30));

    private string Detail()
        => $"status={_studio.Status} readings={_readings.Count} writes={_store.PeerWrites} response={_studio.ResponseTime}";

    [Fact]
    public async Task PeersListed_OfEachReading_ComesOneTimeAfterTheListIsWhole()
    {
        await _inner.ConnectAsync(default);
        await WriteEngineAsync("engine-1", StreamPosition.Zero);
        await WriteEngineAsync("engine-2", StreamPosition.Zero);
        var clears = 0;
        var events = new ConcurrentQueue<(int Clears, int Thread, string[] Shown, string[] Listed)>();
        _studio.Peers.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
                clears++;
        };
        _studio.PeersListed += (sender, e) =>
        {
            Assert.Same(_studio, sender);
            events.Enqueue((clears, Environment.CurrentManagedThreadId, IdsOf(_studio.Peers), IdsOf(e.Peers)));
        };

        _studio.Start(Options("Studio"));
        await WaitUntilAsync(() => events.Count >= 3, detail: Detail);

        var number = 0;
        foreach (var reading in events)
        {
            number++;
            Assert.Equal(number, reading.Clears);
            Assert.Equal(_dispatcher.ThreadId, reading.Thread);
            Assert.Equal(3, reading.Listed.Length);
            Assert.Equal(reading.Listed, reading.Shown);
        }
    }

    private static string[] IdsOf(IEnumerable<PeerInfo> peers) => peers.Select(peer => peer.PeerID).ToArray();

    [Fact]
    public async Task PeersListed_WithListPeersEnabledFalse_DoesNotCome()
    {
        RecordReadings();
        _studio.ListPeersEnabled = false;

        await StartInSyncAsync();
        var writes = _store.PeerWrites;
        await WaitUntilAsync(() => _store.PeerWrites >= writes + 3, detail: Detail);

        Assert.Empty(_readings);
    }

    // The own message moves the tail of the state while the reading waits.
    [Fact]
    public async Task Tail_WithAMessageAfterTheReading_IsTheTailOfTheReading()
    {
        var tailsOfTheState = new ConcurrentQueue<StreamPosition>();
        _studio.PeersListed += (_, _) => tailsOfTheState.Enqueue(_studio.TailId);
        RecordReadings();
        await StartInSyncAsync();
        var gate = new StoreGate();
        _store.AfterReadTail = gate.Hold;
        await WaitUntilAsync(() => gate.IsReached, detail: Detail);
        var tail = await _inner.ReadTailAsync();
        var count = _readings.Count;

        _studio.SendMessage(new MessageOnClick(Guid.NewGuid()));
        await WaitUntilAsync(() => _studio.TailId > tail, detail: Detail);
        _store.AfterReadTail = null;
        gate.Release();
        await WaitUntilAsync(() => _readings.Count >= count + 2, detail: Detail);

        Assert.Equal(tail, _readings.ElementAt(count).Tail);
        Assert.True(tailsOfTheState.ElementAt(count) > tail);
        Assert.Equal(await _inner.ReadTailAsync(), _readings.ElementAt(count + 1).Tail);
    }

    // The push for an engine that is ahead comes after the event, so an error of the handler could stop it.
    [Fact]
    public async Task PeersListed_WithAHandlerThatThrowsTwoTimes_KeepsTheStoreCheck()
    {
        var isThrowing = false;
        var errors = 0;
        await StartInSyncAsync();
        _studio.PeersListed += (_, _) =>
        {
            if (!Volatile.Read(ref isThrowing))
                return;

            Interlocked.Increment(ref errors);
            throw new InvalidOperationException("The handler fails.");
        };
        Volatile.Write(ref isThrowing, true);

        for (var round = 1; round <= 2; round++)
        {
            var pushes = _store.WriteSnapshotCalls;
            var earlier = Volatile.Read(ref errors);
            await WriteEngineAsync("engine-1", new StreamPosition(1000 * round, 0));
            await WaitUntilAsync(() => _store.WriteSnapshotCalls > pushes, detail: Detail);
            Assert.True(Volatile.Read(ref errors) > earlier);
        }

        Volatile.Write(ref isThrowing, false);
        RecordReadings();
        await WriteEngineAsync("engine-2", StreamPosition.Zero);
        await WaitUntilAsync(() => _readings.Any(reading => reading.Peers.Count == 3), detail: Detail);
        await WaitUntilAsync(() => _studio.IsInSync && PeersOf(_studio).Length == 3, detail: Detail);
    }

    [Fact]
    public async Task ResponseTime_BeforeTheFirstWrite_IsNull()
    {
        var gate = new StoreGate();
        _store.BeforeWritePeer = gate.Hold;

        _studio.Start(Options("Studio"));
        await WaitUntilAsync(() => gate.IsReached && _studio.IsInSync, detail: Detail);
        Assert.Null(_studio.ResponseTime);

        gate.Release();
        await WaitUntilAsync(() => _studio.ResponseTime is not null, detail: Detail);
    }

    // The push for an engine that is ahead is a reaction of the store check. No reading comes until it ends.
    [Fact]
    public async Task ResponseTime_DuringALongPush_FollowsEachWrite()
    {
        RecordReadings();
        await StartInSyncAsync();
        var push = new StoreGate();
        _store.BeforeWriteSnapshot = push.Hold;
        await WriteEngineAsync("engine-1", new StreamPosition(1000, 0));
        await WaitUntilAsync(() => push.IsReached, detail: Detail);
        var count = _readings.Count;

        for (var round = 1; round <= 2; round++)
        {
            _store.BeforeWritePeer = () => Task.Delay(SlowWrite);
            await WaitUntilAsync(() => _studio.ResponseTime >= SlowLimit, detail: Detail);
            _store.BeforeWritePeer = null;
            await WaitUntilAsync(() => _studio.ResponseTime < SlowLimit, detail: Detail);
        }

        Assert.Equal(SyncPhase.Pushing, _studio.Phase);
        Assert.Equal(count, _readings.Count);

        push.Release();
        await WaitForNextReadingAsync();
    }

    [Fact]
    public async Task ResponseTime_AfterTwoFailedWrites_IsNullThenHasAValueAgain()
    {
        await StartInSyncAsync();
        var failures = 0;
        _store.BeforeWritePeer = () =>
        {
            Interlocked.Increment(ref failures);
            throw new TimeoutException("The write fails.");
        };

        await WaitUntilAsync(() => Volatile.Read(ref failures) >= 2, detail: Detail);
        await WaitUntilAsync(() => _studio.ResponseTime is null, detail: Detail);
        Assert.True(_studio.IsConnected);

        _store.BeforeWritePeer = null;
        await WaitUntilAsync(() => _studio.ResponseTime is not null, detail: Detail);
    }

    // The write that runs when the connection goes ends well, but its time is an old one.
    [Fact]
    public async Task ResponseTime_AfterALostConnection_StaysNullUntilTheNextWrite()
    {
        await StartInSyncAsync();

        for (var round = 1; round <= 2; round++)
        {
            var gate = new StoreGate();
            _store.BeforeWritePeer = gate.Hold;
            await WaitUntilAsync(() => gate.IsReached, detail: Detail);
            Assert.NotNull(_studio.ResponseTime);

            _store.SetFail(true);
            await WaitUntilAsync(() => _studio.ResponseTime is null, detail: Detail);
            _responseTimes.Clear();
            _store.BeforeWritePeer = null;
            await gate.ReleaseAndSettleAsync();
            Assert.Empty(_responseTimes);

            _store.SetFail(false);
            await WaitUntilAsync(() => _studio.IsConnected && _studio.ResponseTime is not null, detail: Detail);
        }
    }

    // The reading waits in the queue of the host when the peer stops.
    [Fact]
    public async Task Stop_WithAReadingInTheQueue_RaisesNoEvent()
    {
        var queue = new MainloopQueue();
        _studio.SetDispatcher(queue.Post);
        RecordReadings();
        _studio.Start(Options("Studio"));
        await WaitUntilAsync(() =>
        {
            queue.Drain();
            return _studio.IsInSync && !_readings.IsEmpty && _studio.ResponseTime is not null;
        }, detail: Detail);

        // The second write comes after the first reading is in the queue.
        var writes = _store.PeerWrites;
        await WaitUntilAsync(() => _store.PeerWrites >= writes + 3, detail: Detail);
        _studio.Stop();
        await _studio.Stopped;
        var count = _readings.Count;
        _responseTimes.Clear();
        while (queue.Count > 0)
            queue.Drain();

        Assert.Equal(count, _readings.Count);
        Assert.Null(_studio.ResponseTime);
        Assert.Null(Assert.Single(_responseTimes));
    }

    [Fact]
    public async Task Stop_InAHandlerOfTheList_RaisesNoEvent()
    {
        RecordReadings();
        _studio.Peers.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
                _studio.Stop();
        };

        _studio.Start(Options("Studio"));
        await WaitUntilAsync(() => _studio.Phase == SyncPhase.NotStarted, detail: Detail);
        await _studio.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
        await SettleAsync();

        Assert.Empty(_readings);
        Assert.Null(_studio.ResponseTime);
    }
}
