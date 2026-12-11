using System.Threading.Tasks;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using Xunit;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The Studio start check: the peer connects without a join and reports what the user must do.
    public class SyncPeerStartCheckTests
    {
        [Fact]
        public async Task Start_OnEmptyStore_PushesSilently()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status} error={peer.ErrorMessage}");

            var snapshot = await store.ReadSnapshotAsync();
            Assert.NotNull(snapshot);
            Assert.Single(store.Entries);
            Assert.Equal("Connected", peer.Status);
            Assert.Equal(1, peer.SentMessages);
        }

        [Fact]
        public async Task Start_WithEqualSnapshotAndNoNewerEntries_JoinsWithoutTheSnapshot()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var model = ModelWithOneComposition();
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(model, tail));

            var target = new RecordingSyncTarget { Model = model };
            using var peer = CreatePeer(target, store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status} error={peer.ErrorMessage}");

            Assert.Equal(tail, peer.LastAppliedId);
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Empty(target.Applied);
            Assert.Equal("Connected", peer.Status);
            Assert.Equal(StartCheck.AlreadyInSync, await peer.CheckStartAsync());
        }

        [Fact]
        public async Task Start_WithDifferentSnapshot_StaysNotInSync()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), tail));

            var messenger = new ControlMessenger();
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store, messenger);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");

            Assert.False(peer.IsJoined);
            Assert.True(messenger.IsSendingBlocked);
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Equal(StartCheck.NotInSync, await peer.CheckStartAsync());
        }

        [Fact]
        public async Task Start_WithEqualSnapshotAndANewerEntry_IsNotInSync()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var model = ModelWithOneComposition();
            var atSnapshot = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(model, atSnapshot));
            await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));

            var target = new RecordingSyncTarget { Model = model };
            using var peer = CreatePeer(target, store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");

            Assert.False(peer.IsJoined);
            Assert.Equal(StartCheck.NotInSync, await peer.CheckStartAsync());
        }

        [Fact]
        public async Task Start_WithoutSnapshotButANonEmptyStream_IsNotInSync()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));

            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");

            Assert.False(peer.IsJoined);
            Assert.Equal(StartCheck.NotInSync, await peer.CheckStartAsync());
        }

        [Fact]
        public async Task Start_WithASnapshotOfANewerProtocol_SetsUpdateNeededAndDoesNotPush()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var model = ModelWithOneComposition();
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var newer = SnapshotOf(model, tail) with { Protocol = SyncProtocol.Version + 1 };
            await store.WriteSnapshotAsync(newer);

            var messenger = new ControlMessenger();
            var target = new RecordingSyncTarget { Model = model };
            using var peer = CreatePeer(target, store, messenger);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={peer.Status}");

            await peer.PushAsync();

            Assert.False(peer.IsJoined);
            Assert.True(messenger.IsSendingBlocked);
            Assert.Equal("Update needed", peer.Status);
            Assert.Equal(0, peer.SentMessages);
            Assert.Single(store.Entries);
            Assert.Same(newer, await store.ReadSnapshotAsync());
            Assert.Equal(StartCheck.UpdateNeeded, await peer.CheckStartAsync());
        }

        // The model is the same, so only the protocol keeps the peer from a join.
        [Fact]
        public async Task Start_WithASnapshotOfAnOlderProtocol_WaitsForAPush()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            var older = await WriteOlderSnapshotAsync(store, target.Model);
            var messenger = new ControlMessenger();
            using var peer = CreatePeer(target, store, messenger);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.Phase == SyncPhase.OlderStore, detail: () => $"status={peer.Status}");

            Assert.False(peer.IsJoined);
            Assert.False(peer.CanPull);
            Assert.True(messenger.IsSendingBlocked);
            Assert.Equal("Older data in Redis", peer.Status);
            Assert.Equal("The data in Redis comes from an older CMiX. Push replaces it with the open project.", peer.ErrorMessage);
            Assert.Equal(StartCheck.OlderStore, await peer.CheckStartAsync());

            await peer.JoinAsync();
            await SettleAsync();

            Assert.False(peer.IsJoined);
            Assert.Equal(SyncPhase.OlderStore, peer.Phase);
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Empty(target.Applied);
            Assert.Same(older, await store.ReadSnapshotAsync());
        }

        [Fact]
        public async Task Push_OverASnapshotOfAnOlderProtocol_JoinsWithTheLocalState()
        {
            var store = new InMemorySyncStore();
            await WriteOlderSnapshotAsync(store, ModelWithOneComposition());
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store);
            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.Phase == SyncPhase.OlderStore, detail: () => $"status={peer.Status}");

            await peer.PushAsync();

            Assert.True(peer.IsJoined);
            Assert.Equal(SyncPhase.Connected, peer.Phase);
            Assert.Equal(string.Empty, peer.ErrorMessage);
            var snapshot = await store.ReadSnapshotAsync();
            Assert.Equal(SyncProtocol.Version, snapshot.Protocol);
            Assert.Equal(ProjectStateHash.Compute(target.Model), ProjectStateHash.Compute(ModelOf(snapshot)));
        }

        // Another Studio pushes. The start check of the next store check makes a pull possible.
        [Fact]
        public async Task StoreCheck_AfterAPushOfAnotherPeer_AllowsAPull()
        {
            var store = new InMemorySyncStore();
            await WriteOlderSnapshotAsync(store, ModelWithOneComposition());
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store);
            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.Phase == SyncPhase.OlderStore, detail: () => $"status={peer.Status}");

            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), await store.ReadTailAsync()));
            await WaitUntilAsync(() => peer.Phase == SyncPhase.NotInSync, detail: () => $"status={peer.Status}");

            Assert.True(peer.CanPull);
            Assert.Equal(string.Empty, peer.ErrorMessage);
        }

        private static async Task<Snapshot> WriteOlderSnapshotAsync(InMemorySyncStore store, ProjectModel model)
        {
            await store.ConnectAsync(default);
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var older = OlderSnapshotOf(model, tail);
            await store.WriteSnapshotAsync(older);
            return older;
        }

        [Fact]
        public async Task Pull_AfterNotInSync_AdoptsTheStoreState()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var storeModel = ModelWithOneComposition();
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(storeModel, tail));

            var messenger = new ControlMessenger();
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store, messenger);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");

            await peer.JoinAsync();

            Assert.True(peer.IsJoined);
            Assert.False(messenger.IsSendingBlocked);
            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(storeModel), ProjectStateHash.Compute(target.Model));
        }

        [Fact]
        public async Task Push_AfterNotInSync_PublishesTheLocalState()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), tail));

            var messenger = new ControlMessenger();
            var localModel = ModelWithOneComposition();
            var target = new RecordingSyncTarget { Model = localModel };
            using var peer = CreatePeer(target, store, messenger);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");

            await peer.PushAsync();

            Assert.True(peer.IsJoined);
            Assert.False(messenger.IsSendingBlocked);
            Assert.Single(store.Entries);
            var snapshot = await store.ReadSnapshotAsync();
            Assert.Equal(ProjectStateHash.Compute(localModel), ProjectStateHash.Compute(ModelOf(snapshot)));
        }

        [Fact]
        public async Task Reconnect_WhileNotInSync_RunsTheCheckAgain()
        {
            var inner = new InMemorySyncStore();
            await inner.ConnectAsync(default);
            var model = ModelWithOneComposition();
            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await inner.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), tail));

            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget { Model = model };
            using var peer = CreatePeer(target, store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsConnected && peer.Status == "Not in sync", detail: () => $"status={peer.Status}");
            Assert.Equal(StartCheck.NotInSync, await peer.CheckStartAsync());

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected);
            await inner.WriteSnapshotAsync(SnapshotOf(model, tail));
            store.SetFail(false);

            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status} error={peer.ErrorMessage}");

            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Equal("Connected", peer.Status);
        }
        [Fact]
        public async Task Start_WithConnectionEventsDuringTheStartCheck_PushesOnce()
        {
            for (var i = 0; i < 10; i++)
            {
                var inner = new InMemorySyncStore();
                var store = new ReconnectingSyncStore(inner);
                var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
                using var peer = CreatePeer(target, store);

                peer.Start(Options("Studio"));
                await WaitUntilAsync(() => peer.IsJoined, 5000, () => $"iteration {i} status={peer.Status}");
                // The store keeps sending its connection events. A second push must not come.
                await SettleAsync();

                Assert.Equal(1, peer.SentMessages);
                Assert.Single(inner.Entries);
            }
        }
    }
}
