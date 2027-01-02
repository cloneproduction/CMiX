// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Foundation.Networking.Sync;

// Compares the local state with the store state, and says what the peer must do. It changes nothing.
internal sealed class StartEvaluator
{
    private readonly ISyncTarget _target;
    private readonly SyncDispatcher _dispatcher;

    public StartEvaluator(ISyncTarget target, SyncDispatcher dispatcher)
    {
        _target = target;
        _dispatcher = dispatcher;
    }

    // Position is the stream position the peer keeps when it is already in sync.
    public async Task<StartEvaluation> EvaluateAsync(SyncRun run)
    {
        var store = run.Store;
        var snapshot = await store.ReadSnapshotAsync().ConfigureAwait(false);
        var tail = await store.ReadTailAsync().ConfigureAwait(false);

        switch (SyncRules.DataOf(snapshot?.Protocol))
        {
            case StoreData.Empty:
                if (tail != StreamPosition.Zero)
                    return new StartEvaluation(StartCheck.NotInSync, tail);
                if (await IsShowWithoutStoreAsync(run).ConfigureAwait(false))
                    return new StartEvaluation(StartCheck.ShowWithoutStore, tail);
                return new StartEvaluation(StartCheck.PushSilently, tail);
            case StoreData.Newer:
                return new StartEvaluation(StartCheck.UpdateNeeded, tail);
            case StoreData.Older:
                return new StartEvaluation(StartCheck.OlderStore, tail);
        }

        // Entries after the snapshot are edits the local state does not have.
        if (tail > snapshot.StreamId)
            return new StartEvaluation(StartCheck.NotInSync, tail);

        var local = await _dispatcher.DispatchAsync(() => _target.Capture()).ConfigureAwait(false);
        var stored = MessageApplier.DecodeModel(snapshot);
        var same = _target.AreSame(local, stored);
        return new StartEvaluation(same ? StartCheck.AlreadyInSync : StartCheck.NotInSync, snapshot.StreamId);
    }

    // The store is empty. An engine keeps its position when Redis loses its data, so a position above zero is a show.
    public async Task<bool> IsShowWithoutStoreAsync(SyncRun run)
    {
        if (run.IsShowWithoutStore)
            return true;

        var peers = await run.Store.ListPeersAsync().ConfigureAwait(false);
        return peers.Any(peer => peer.IsEngine && peer.LastAppliedId > StreamPosition.Zero);
    }
}
