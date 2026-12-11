// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The first connect of a run. The store is in memory.
    public class SyncPeerConnectionTests
    {
        [Fact]
        public async Task Connect_LateAndWithNoEvent_JoinsThroughThePoll()
        {
            var inner = new InMemorySyncStore();
            await WriteProjectSnapshotAsync(inner);
            var store = new SilentSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => store.ConnectCalls >= 2);
            Assert.False(peer.IsConnected);
            Assert.False(peer.IsJoined);

            store.SetConnected();

            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status} error={peer.ErrorMessage}");
            Assert.True(peer.IsConnected);
            Assert.Equal(1, target.SnapshotsApplied);
        }

        [Fact]
        public async Task Connect_ThatThrows_ShowsTheError()
        {
            var store = new SilentSyncStore(new InMemorySyncStore()) { ConnectError = new InvalidOperationException("The connect failed.") };
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);

            peer.StartAndJoin(Options("Engine"));

            await WaitUntilAsync(() => peer.ErrorMessage == "The connect failed.", detail: () => $"error={peer.ErrorMessage}");
            Assert.False(peer.IsConnected);
            Assert.False(peer.IsJoined);
            Assert.Equal(0, target.SnapshotsApplied);

            peer.Stop();
            await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }
}
