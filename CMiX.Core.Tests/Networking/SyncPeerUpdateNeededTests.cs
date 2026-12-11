// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The peer on a store with the data of a newer CMiX. The store is in memory.
    public class SyncPeerUpdateNeededTests
    {
        [Fact]
        public async Task StoreCheck_OfAnEngineOnANewerSnapshot_ReadsItOnceAndJoinsOnAnOwnVersion()
        {
            var inner = new InMemorySyncStore();
            await inner.ConnectAsync(default);
            await inner.WriteSnapshotAsync(NewerSnapshot(StreamPosition.Zero));
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, store, isWriter: false);

            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={engine.Status}");
            await WaitForStoreChecksAsync(store, 6);

            Assert.Equal(1, store.SnapshotReadCalls);
            Assert.Equal(SyncPhase.UpdateNeeded, engine.Phase);
            Assert.False(engine.IsJoined);

            var model = ModelWithOneComposition();
            await inner.WriteSnapshotAsync(SnapshotOf(model, StreamPosition.Zero));
            await WaitUntilAsync(() => engine.IsJoined && engine.Phase == SyncPhase.Connected, detail: () => $"status={engine.Status}");

            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
        }

        [Fact]
        public async Task StoreCheck_OfAnEngineWhoseJoinFails_JoinsAtTheNextCheck()
        {
            var inner = new InMemorySyncStore(1000000);
            await WriteEntryAndSnapshotAsync(inner, ModelWithOneComposition());
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, store, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined, detail: () => $"status={engine.Status}");

            // An engine that joined one time has no other retry than the store check.
            var replacement = new InMemorySyncStore();
            var model = ModelWithOneComposition();
            var tail = await WriteEntryAndSnapshotAsync(replacement, model, SyncProtocol.Version + 1);
            store.Replace(replacement);
            await WaitUntilAsync(() => engine.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={engine.Status}");

            var reads = 0;
            store.BeforeReadSnapshot = () => Interlocked.Increment(ref reads) == 1
                ? throw new TimeoutException("The snapshot read failed.")
                : Task.CompletedTask;
            await replacement.WriteSnapshotAsync(SnapshotOf(model, tail));
            await WaitUntilAsync(() => Volatile.Read(ref reads) > 0);

            await WaitUntilAsync(() => engine.IsJoined && engine.Phase == SyncPhase.Connected,
                detail: () => $"status={engine.Status} reads={reads}");
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
        }

        // The store check is silent, so only the pull can clear the state.
        [Fact]
        public async Task Pull_AfterTheStoreGotAnOwnVersion_ClearsUpdateNeeded()
        {
            var inner = new InMemorySyncStore();
            await inner.ConnectAsync(default);
            await inner.WriteSnapshotAsync(NewerSnapshot(StreamPosition.Zero));
            using var engine = CreatePeer(new RecordingSyncTarget(), new TracingSyncStore(inner, new SyncTrace()), isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={engine.Status}");

            await inner.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), StreamPosition.Zero));
            await engine.JoinAsync();

            Assert.True(engine.IsJoined);
            Assert.Equal(SyncPhase.Connected, engine.Phase);
        }

        [Fact]
        public async Task StoreCheck_OfAStudioOnAStoreThatLostItsNewerSnapshot_PushesNothing()
        {
            var inner = new InMemorySyncStore();
            await inner.ConnectAsync(default);
            await inner.WriteSnapshotAsync(NewerSnapshot(StreamPosition.Zero));
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var studio = CreatePeer(target, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={studio.Status}");

            inner.ClearSnapshot();
            await WaitForStoreChecksAsync(store, 4);
            await studio.PushAsync();

            Assert.Equal(SyncPhase.UpdateNeeded, studio.Phase);
            Assert.False(studio.IsJoined);
            Assert.Empty(inner.Entries);
            Assert.Equal(0, store.WriteSnapshotCalls);
        }

        [Fact]
        public async Task StoreCheck_OfAStudioThatFindsAnOwnVersion_IsNotInSyncAndCanPush()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            await store.WriteSnapshotAsync(NewerSnapshot(StreamPosition.Zero));
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var studio = CreatePeer(target, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={studio.Status}");

            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), StreamPosition.Zero));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.NotInSync, detail: () => $"status={studio.Status}");

            Assert.False(studio.IsJoined);
            Assert.Empty(store.Entries);

            await studio.PushAsync();

            Assert.True(studio.IsJoined);
            Assert.Equal(SyncPhase.Connected, studio.Phase);
            var snapshot = await store.ReadSnapshotAsync();
            Assert.Equal(ProjectStateHash.Compute(target.Model), ProjectStateHash.Compute(ModelOf(snapshot)));
        }

        // The replacement holds a snapshot of a newer protocol, so the Studio shows Update needed.
        [Fact]
        public async Task StoreCheck_OfAJoinedStudioOnAReplacementWithANewerSnapshot_AppendsNothing()
        {
            var store = new WrappingSyncStore(new InMemorySyncStore(1000000));
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var studio = CreatePeer(target, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined, detail: () => $"status={studio.Status}");

            var replacement = new InMemorySyncStore();
            await replacement.ConnectAsync(default);
            var tail = await replacement.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await replacement.WriteSnapshotAsync(NewerSnapshot(tail));
            store.Replace(replacement);
            await WaitUntilAsync(() => studio.Phase == SyncPhase.UpdateNeeded, detail: () => $"status={studio.Status}");

            Assert.False(studio.IsJoined);

            studio.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await SettleAsync();

            Assert.Equal(1, studio.PendingMessages);
            Assert.Single(replacement.Entries);
            Assert.Equal(0, target.SnapshotsApplied);
        }

        private static Snapshot NewerSnapshot(StreamPosition id)
            => SnapshotOf(ModelWithOneComposition(), id) with { Protocol = SyncProtocol.Version + 1 };

        // Each store check begins with a write of the peer.
        private static Task WaitForStoreChecksAsync(WrappingSyncStore store, int count)
        {
            var start = store.PeerWrites;
            return WaitUntilAsync(() => store.PeerWrites >= start + count, detail: () => $"writes={store.PeerWrites}");
        }
    }
}
