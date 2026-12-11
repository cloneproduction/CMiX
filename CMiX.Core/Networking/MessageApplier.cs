// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Networking
{
    // Applies the entries and the snapshots of the store to the local state. It lives as long as the peer.
    internal sealed class MessageApplier
    {
        private readonly record struct DecodedEntry(StreamEntry Entry, MessageEnvelope Envelope, bool IsIgnored);

        private readonly ISyncTarget _target;
        private readonly string _peerId;
        private readonly SyncState _state;
        // Only the dispatcher touches it.
        private readonly AppliedMemory _applied = new();

        public MessageApplier(ISyncTarget target, string peerId, SyncState state)
        {
            _target = target;
            _peerId = peerId;
            _state = state;
        }

        public event EventHandler<MessageAppliedEventArgs> MessageApplied;

        // Raised on the dispatcher thread after the target applied a snapshot.
        public event EventHandler SnapshotApplied;

        public static ProjectModel DecodeModel(Snapshot snapshot)
            => MessagePackSerialization.Deserialize<ProjectModel>(new ReadOnlyMemory<byte>(snapshot.Model));

        public async Task ReplayAsync(SyncRun run, StreamPosition position)
        {
            var ct = run.Cts.Token;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var entries = await run.Step(run.Store.ReadRangeAsync(position, run.Timings.ReadBatch)).ConfigureAwait(false);
                if (entries.Count == 0) return;

                await run.Step(ApplyEntriesAsync(run, entries)).ConfigureAwait(false);

                position = entries[entries.Count - 1].Id;
            }
        }

        // One action per batch. The run check inside it covers the whole batch.
        public async Task ApplyEntriesAsync(SyncRun run, IReadOnlyList<StreamEntry> entries)
        {
            if (entries.Count == 0) return;

            var batch = new List<DecodedEntry>(entries.Count);
            foreach (var entry in entries)
                batch.Add(Decode(entry));

            await run.DispatchAsync(() =>
            {
                foreach (var decoded in batch)
                    ApplyDecoded(decoded);
            }).ConfigureAwait(false);
        }

        private DecodedEntry Decode(StreamEntry entry)
        {
            MessageEnvelope envelope = null;
            try
            {
                envelope = MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(entry.Envelope));
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }

            return new DecodedEntry(entry, envelope, IsIgnored(envelope));
        }

        // A peer never applies its own message or the message of another protocol.
        private bool IsIgnored(MessageEnvelope envelope)
        {
            if (envelope?.Payload == null) return true;
            if (envelope.Protocol != SyncProtocol.Version) return true;

            return envelope.SenderID == _peerId;
        }

        // Runs on the dispatcher thread.
        private void ApplyDecoded(DecodedEntry decoded)
        {
            var (entry, envelope, ignored) = decoded;
            var payload = envelope?.Payload;
            // A timed out append that reached the store is sent again, so an entry can arrive twice.
            var apply = !ignored && !_applied.IsDuplicate(envelope.MessageID);

            if (apply)
            {
                try
                {
                    _target.Apply(payload);
                    // A snapshot entry forgets the applied IDs and raises SnapshotApplied.
                    if (payload is MessageProjectSnapshot)
                        ForgetAppliedAndRaise();

                    _state.AppliedMessages++;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    _state.ErrorMessage = ex.Message;
                }
            }

            // Ignored entries and duplicates also move the position.
            _state.AdvanceTo(entry.Id);

            // MessageApplied comes after the position.
            if (apply) MessageApplied?.Invoke(this, new MessageAppliedEventArgs(entry, payload));
        }

        private void ForgetAppliedAndRaise()
        {
            _applied.Forget();
            SnapshotApplied?.Invoke(this, EventArgs.Empty);
        }

        // Runs on the dispatcher thread.
        public void ApplySnapshot(ProjectModel model, StreamPosition position)
        {
            _target.ApplySnapshot(model);
            ForgetAppliedAndRaise();
            // The positions come after the snapshot, Forget and SnapshotApplied.
            _state.AdvanceTo(position);
        }
    }
}
