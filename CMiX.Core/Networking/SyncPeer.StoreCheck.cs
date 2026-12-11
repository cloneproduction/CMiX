// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        private IReadOnlyDictionary<string, string> PeerFields() => new Dictionary<string, string>
        {
            ["name"] = Name,
            ["role"] = Role,
            ["host"] = Environment.MachineName,
            ["lastAppliedId"] = _state.LastAppliedId.ToString(),
            [SyncProtocol.Field] = SyncProtocol.Version.ToString(CultureInfo.InvariantCulture)
        };

        private async Task OnStoreCheckedAsync(SyncRun run, StoreCheckResult result)
        {
            var gap = false;
            var behindTail = false;
            await run.DispatchAsync(() =>
            {
                behindTail = _state.IsJoined && SyncRules.IsBehindTail(result.Tail, result.Position, _state.LastAppliedId);
                // The tail of another store is the true one. Every other result only moves it up.
                if (result.Tail > _state.TailId || behindTail) _state.TailId = result.Tail;
                if (result.Peers != null) _state.ReplacePeers(result.Peers);
                // The recovery sees the same gap, so the check skips while it runs.
                gap = _state.IsJoined && !_state.IsRecovering && (behindTail || SyncRules.HasGap(result.SnapshotID, result.Oldest, _state.LastAppliedId));

                // The store lost the snapshot, for example after a restart. The writer makes a new one.
                if (_state.IsJoined && _compactor != null && result.SnapshotID == StreamPosition.Zero)
                    _compactor.Request();
            }).ConfigureAwait(false);

            // A writer can have pushed since the last store check.
            if (_state.IsStoreOlder)
            {
                var protocol = await run.Step(run.Store.ReadSnapshotProtocolAsync()).ConfigureAwait(false);
                if (SyncRules.DataOf(protocol) == StoreData.Older) return;

                await _pushPull.JoinOrCheckAsync(run).ConfigureAwait(false);
                return;
            }

            // After the store check: a gap starts the re-join, the full join when the peer is behind the tail.
            if (!gap) return;

            if (behindTail)
                await _pushPull.PullAsync(run).ConfigureAwait(false);
            else
                await _pushPull.RejoinAfterGapAsync(run).ConfigureAwait(false);
        }
    }
}
