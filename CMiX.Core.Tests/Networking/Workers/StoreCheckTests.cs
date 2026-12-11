// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Store;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking.Workers
{
    // A store check that starts a long join. A gate holds the join in its snapshot read.
    public class StoreCheckTests
    {
        private readonly RecordingSyncTarget _target = new();
        private readonly InMemorySyncStore _first = new(1000000);
        private readonly WrappingSyncStore _store;
        private readonly InMemorySyncStore _replacement = new();
        private readonly StoreGate _gate = new();
        // The snapshot reads before the held join.
        private int _snapshotReads;

        public StoreCheckTests() => _store = new WrappingSyncStore(_first);

        [Fact]
        public async Task RunAsync_DuringALongJoin_KeepsThePeerAliveAndStartsNoSecondJoin()
        {
            using var peer = CreatePeer(_target, _store, isWriter: false);
            await HoldJoinAsync(peer);

            var writes = _store.PeerWrites;
            await WaitUntilAsync(() => _store.PeerWrites >= writes + 4, detail: () => $"writes={_store.PeerWrites}");
            _gate.Release();

            var tail = await _replacement.ReadTailAsync();
            await WaitUntilAsync(() => peer.IsInSync && peer.LastAppliedId == tail, detail: () => $"status={peer.Status} last={peer.LastAppliedId}");
            await SettleAsync();
            Assert.Equal(_snapshotReads + 1, _store.SnapshotReadCalls);
            Assert.Equal(1, _target.SnapshotsApplied);
        }

        [Fact]
        public async Task RunAsync_StoppedDuringALongJoin_EndsAfterTheJoin()
        {
            using var peer = CreatePeer(_target, _store, isWriter: false);
            // Only the held join can keep the stop open.
            peer.Timings = Fast with { StopTimeout = TimeSpan.FromSeconds(30) };
            await HoldJoinAsync(peer);

            peer.Stop();
            var stopped = peer.Stopped;
            await SettleAsync();

            Assert.False(stopped.IsCompleted);
            Assert.False(_store.IsDisposed);

            _gate.Release();
            await stopped.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(_store.IsDisposed);
            Assert.Equal(0, _target.SnapshotsApplied);
            Assert.False(peer.IsJoined);
        }

        // Another store comes behind the address. Its tail is behind the position, so the store check of an engine joins again.
        private async Task HoldJoinAsync(SyncPeer peer)
        {
            await _first.ConnectAsync(default);
            await _first.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsInSync, detail: () => $"status={peer.Status}");

            _snapshotReads = _store.SnapshotReadCalls;
            _store.BeforeReadSnapshot = _gate.Hold;
            await WriteEntryAndSnapshotAsync(_replacement, ModelWithOneComposition());
            _store.Replace(_replacement);
            await WaitUntilAsync(() => _gate.IsReached, detail: () => $"status={peer.Status}");
        }
    }
}
