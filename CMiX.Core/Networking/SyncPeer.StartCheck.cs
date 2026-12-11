// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        // Compares the local state with the store state. It reads only, and changes nothing.
        public async Task<StartCheck> CheckStartAsync()
        {
            var run = Volatile.Read(ref _run);
            if (run == null) return StartCheck.NotInSync;

            var result = await EvaluateStartAsync(run.Store).ConfigureAwait(false);
            return result.Check;
        }

        // Position is the stream position the peer keeps when it is already in sync.
        private async Task<StartEvaluation> EvaluateStartAsync(ISyncStore store)
        {
            var snapshot = await store.ReadSnapshotAsync().ConfigureAwait(false);
            var tail = await store.ReadTailAsync().ConfigureAwait(false);

            switch (SyncRules.DataOf(snapshot?.Protocol))
            {
                // No snapshot and an empty stream gives PushSilently.
                case StoreData.Empty:
                    return new StartEvaluation(tail == StreamPosition.Zero ? StartCheck.PushSilently : StartCheck.NotInSync, tail);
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
            var same = ProjectStateHash.Compute(local) == ProjectStateHash.Compute(stored);
            return new StartEvaluation(same ? StartCheck.AlreadyInSync : StartCheck.NotInSync, snapshot.StreamId);
        }

        // Runs under the join lock. NotInSync leaves the peer blocked until the user pushes or pulls.
        private Task RunStartCheckAsync(SyncRun run)
            => RunUnderJoinLockAsync(run, () => CheckStartLockedAsync(run));

        private async Task CheckStartLockedAsync(SyncRun run)
        {
            // A check queued after a join does nothing.
            if (_state.IsJoined) return;

            await SetActivityAsync(SyncPhase.Checking).ConfigureAwait(false);
            var result = await run.Step(EvaluateStartAsync(run.Store)).ConfigureAwait(false);

            // The activity clears before the check acts, and again in the finally of the lock.
            await SetActivityAsync(null).ConfigureAwait(false);

            switch (result.Check)
            {
                case StartCheck.PushSilently:
                    await PushLockedAsync(run).ConfigureAwait(false);
                    break;
                case StartCheck.NotInSync:
                    await run.DispatchAsync(() =>
                    {
                        _state.IsJoined = false;
                        _state.ClearStoreOlder();
                    }).ConfigureAwait(false);
                    break;
                case StartCheck.UpdateNeeded:
                    await MarkUpdateNeededAsync(run).ConfigureAwait(false);
                    break;
                case StartCheck.OlderStore:
                    await MarkStoreOlderAsync(run).ConfigureAwait(false);
                    break;
                default:
                    await run.Follower.StopAsync().ConfigureAwait(false);
                    await run.DispatchAsync(() =>
                    {
                        _state.LastAppliedId = result.Position;
                        _state.TailId = result.Position;
                        MarkJoined(run);
                    }).ConfigureAwait(false);
                    break;
            }
        }
    }
}
