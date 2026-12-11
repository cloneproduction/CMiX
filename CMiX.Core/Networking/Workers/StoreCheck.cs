// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    // Writes the own store check and reads the stream tail, the snapshot position and, when asked,
    // the peer list, once per interval.
    public sealed class StoreCheck
    {
        private readonly ISyncStore _store;
        private readonly string _peerId;
        private readonly Func<IReadOnlyDictionary<string, string>> _fields;
        private readonly Func<bool> _listPeers;
        private readonly Func<StreamPosition> _position;
        private readonly Func<StoreCheckResult, Task> _onChecked;
        private readonly SyncTimings _timings;

        public StoreCheck(ISyncStore store, string peerId, Func<IReadOnlyDictionary<string, string>> fields, Func<bool> listPeers,
            Func<StreamPosition> position, Func<StoreCheckResult, Task> onChecked, SyncTimings timings)
        {
            _store = store;
            _peerId = peerId;
            _fields = fields;
            _listPeers = listPeers;
            _position = position;
            _onChecked = onChecked;
            _timings = timings;
        }

        public async Task RunAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await _store.WritePeerAsync(_peerId, _fields(), _timings.PeerTimeToLive).ConfigureAwait(false);
                    // The position is taken before the tail. Own appends after that can move the position past the tail.
                    var position = _position();
                    var tail = await _store.ReadTailAsync().ConfigureAwait(false);
                    var snapshotId = await _store.ReadSnapshotIdAsync().ConfigureAwait(false);

                    // A joined peer is at or above the snapshot, so the oldest entry is read only
                    // when a gap is possible.
                    var oldest = (StreamPosition?)null;
                    if (snapshotId > _position())
                    {
                        var entry = await _store.ReadOldestAsync().ConfigureAwait(false);
                        oldest = entry?.Id;
                    }

                    var peers = _listPeers() ? await _store.ListPeersAsync().ConfigureAwait(false) : null;
                    await _onChecked(new StoreCheckResult(tail, snapshotId, oldest, peers, position)).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }

                try
                {
                    await Task.Delay(_timings.StoreCheckInterval, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
