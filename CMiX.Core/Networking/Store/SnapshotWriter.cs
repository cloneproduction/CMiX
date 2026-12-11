// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Networking.Store
{
    // Writes the snapshot of this peer and trims the stream. The caller makes its own checks between the two.
    internal sealed class SnapshotWriter
    {
        private readonly ISyncStore _store;
        private readonly string _peerId;

        public SnapshotWriter(ISyncStore store, string peerId)
        {
            _store = store;
            _peerId = peerId;
        }

        public Task WriteAsync(ProjectModel model, StreamPosition position)
        {
            var bytes = MessagePackSerialization.Serialize(model);
            return _store.WriteSnapshotAsync(new Snapshot(bytes, position, _peerId, DateTime.UtcNow, SyncProtocol.Version));
        }

        public Task TrimAsync(StreamPosition minId, StreamPosition position) => _store.TrimAsync(minId, position);
    }
}
