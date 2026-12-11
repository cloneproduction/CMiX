// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The peer with a dispatcher on its own thread, as the Studio and the engine run. The store is in memory.
    public sealed class SyncPeerDispatcherTests : IDisposable
    {
        private readonly SingleThreadDispatcher _dispatcher = new();
        private readonly ThreadRecordingSyncTarget _target = new();
        private readonly ConcurrentQueue<int> _snapshotAppliedThreads = new();

        public void Dispose() => _dispatcher.Dispose();

        [Fact]
        public async Task Join_FromASnapshot_AppliesItAndReplaysTheTail()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshot = await store.ReadSnapshotAsync();
            var first = new MessageOnClick(Guid.NewGuid());
            var second = new MessageOnClick(Guid.NewGuid());
            await store.AppendAsync(Envelope("other", first));
            var tail = await store.AppendAsync(Envelope("other", second));
            using var peer = CreateEngine(store);
            // The position moves after SnapshotApplied.
            var positionAtEvent = new ConcurrentQueue<StreamPosition>();
            peer.SnapshotApplied += (_, _) => positionAtEvent.Enqueue(peer.LastAppliedId);

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));

            Assert.Equal(StreamPosition.Zero, Assert.Single(positionAtEvent));
            Assert.Equal(1, _target.Inner.SnapshotsApplied);
            Assert.Equal(HashOf(snapshot), ProjectStateHash.Compute(_target.Inner.Model));
            Assert.Equal(new IMessage[] { first, second }, _target.Inner.Applied);
            Assert.Equal(2, peer.AppliedMessages);
            Assert.Equal(tail, peer.LastAppliedId);
            Assert.True(peer.IsInSync);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Join_AfterNotInSync_AdoptsTheStore()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshot = await store.ReadSnapshotAsync();
            using var peer = CreateStudio(store);

            peer.Start(Options("Studio"));
            await WaitForNotInSyncAsync(peer);
            await peer.JoinAsync();

            Assert.True(peer.IsJoined);
            Assert.Equal(1, _target.Inner.SnapshotsApplied);
            Assert.Equal(HashOf(snapshot), ProjectStateHash.Compute(_target.Inner.Model));
            Assert.Equal(snapshot.StreamId, peer.LastAppliedId);
            Assert.Equal(string.Empty, peer.ErrorMessage);
            Assert.Single(store.Entries);

            // The follower runs after the join.
            var message = new MessageOnClick(Guid.NewGuid());
            await store.AppendAsync(Envelope("other", message));
            await WaitUntilAsync(() => peer.AppliedMessages == 1, detail: () => DetailOf(peer));
            Assert.Equal(message, Assert.Single(_target.Inner.Applied));
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Join_WithASnapshotThatThrows_ShowsTheErrorAndCanJoinLater()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshot = await store.ReadSnapshotAsync();
            using var peer = CreateStudio(store);
            peer.Start(Options("Studio"));
            await WaitForNotInSyncAsync(peer);

            _target.ApplySnapshotError = new InvalidOperationException("The snapshot failed.");
            await peer.JoinAsync();

            Assert.Equal("The snapshot failed.", peer.ErrorMessage);
            Assert.False(peer.IsJoined);
            Assert.Equal(StreamPosition.Zero, peer.LastAppliedId);
            Assert.Equal(SyncPhase.NotInSync, peer.Phase);

            _target.ApplySnapshotError = null;
            await peer.JoinAsync();

            Assert.True(peer.IsJoined);
            Assert.Equal(string.Empty, peer.ErrorMessage);
            Assert.Equal(1, _target.Inner.SnapshotsApplied);
            Assert.Equal(snapshot.StreamId, peer.LastAppliedId);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Push_AfterNotInSync_WritesTheLocalState()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            _target.Inner.Model = ModelWithOneComposition();
            using var peer = CreateStudio(store);

            peer.Start(Options("Studio"));
            await WaitForNotInSyncAsync(peer);
            await peer.PushAsync();

            var entry = Assert.Single(store.Entries);
            var snapshot = await store.ReadSnapshotAsync();
            Assert.Equal(ProjectStateHash.Compute(_target.Inner.Model), HashOf(snapshot));
            Assert.Equal(entry.Id, snapshot.StreamId);
            Assert.Equal(entry.Id, peer.LastAppliedId);
            Assert.Equal(entry.Id, peer.LastSentId);
            Assert.Equal(entry.Id, peer.TailId);
            Assert.Equal(1, peer.SentMessages);
            Assert.True(peer.IsJoined);
            Assert.Equal(0, _target.Inner.SnapshotsApplied);
            Assert.Empty(_target.Inner.Applied);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task StartCheck_OnTheSameState_JoinsWithoutAnApply()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshot = await store.ReadSnapshotAsync();
            _target.Inner.Model = ModelOf(snapshot);
            using var peer = CreateStudio(store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));

            Assert.Equal(snapshot.StreamId, peer.LastAppliedId);
            Assert.True(peer.IsInSync);
            Assert.Equal(1, _target.Captures);
            Assert.Equal(0, _target.Inner.SnapshotsApplied);
            Assert.Empty(_target.Inner.Applied);
            Assert.Single(store.Entries);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task StartCheck_OnAnotherState_StaysNotInSync()
        {
            var store = await StoreWithSnapshotAsync(new InMemorySyncStore());
            _target.Inner.Model = ModelWithOneComposition();
            using var peer = CreateStudio(store);

            peer.Start(Options("Studio"));
            await WaitForNotInSyncAsync(peer);
            await SettleAsync();

            Assert.False(peer.IsJoined);
            Assert.Equal(SyncPhase.NotInSync, peer.Phase);
            Assert.Equal(0, _target.Inner.SnapshotsApplied);
            Assert.Single(store.Entries);
            Assert.Equal(string.Empty, peer.ErrorMessage);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Recovery_AfterATrimPastThePosition_AppliesTheSnapshot()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            using var peer = CreateEngine(store);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0, detail: () => DetailOf(peer));
            await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var model = ModelWithOneComposition();
            await inner.WriteSnapshotAsync(SnapshotOf(model, tail));
            await inner.TrimAsync(tail);
            store.SetFail(false);

            await WaitUntilAsync(() => peer.IsInSync && peer.LastAppliedId == tail, 15000, () => DetailOf(peer));
            Assert.Equal(1, _target.Inner.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(_target.Inner.Model));
            Assert.Empty(_target.Inner.Applied);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Restart_DuringAJoin_JoinsOnTheNewStoreOnly()
        {
            var innerA = await StoreWithSnapshotAsync(new InMemorySyncStore(1000000));
            var storeA = new WrappingSyncStore(innerA);
            var storeB = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshotB = await storeB.ReadSnapshotAsync();
            var gate = new StoreGate();
            storeA.BeforeReadSnapshot = gate.Hold;
            using var peer = CreateEngine(storeA, storeB);

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => gate.IsReached, detail: () => DetailOf(peer));
            peer.StartAndJoin(Options("Engine"));

            // The held read keeps the old store open until the stop timeout. Connect it again, so the read gives a snapshot.
            await WaitUntilAsync(() => !innerA.IsConnected);
            await innerA.ConnectAsync(default);
            gate.Release();

            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));
            await SettleAsync();
            Assert.Equal(1, _target.Inner.SnapshotsApplied);
            Assert.Equal(HashOf(snapshotB), ProjectStateHash.Compute(_target.Inner.Model));
            Assert.Equal(snapshotB.StreamId, peer.LastAppliedId);
            Assert.True(peer.IsInSync);
            Assert.Equal(string.Empty, peer.ErrorMessage);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Stop_OfAJoinedPeer_ResetsThePositionsAndCompletes()
        {
            var store = new InMemorySyncStore();
            using var peer = CreateStudio(store);
            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));
            Assert.NotEqual(StreamPosition.Zero, peer.LastSentId);
            Assert.NotEqual(StreamPosition.Zero, peer.LastAppliedId);

            peer.Stop();
            Assert.Equal(SyncPhase.NotStarted, peer.Phase);
            await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
            await FlushAsync();

            Assert.Equal(StreamPosition.Zero, peer.LastSentId);
            Assert.Equal(StreamPosition.Zero, peer.LastAppliedId);
            Assert.Equal(StreamPosition.Zero, peer.TailId);
            Assert.False(peer.IsConnected);
            Assert.False(peer.IsJoined);
            Assert.False(store.IsConnected);
            AssertEveryCallOnTheDispatcher();
        }

        [Fact]
        public async Task Compaction_AfterAStructuralMessage_WritesASnapshotAtTheMessage()
        {
            var store = new InMemorySyncStore();
            using var peer = CreateStudio(store);
            peer.CompactionEnabled = true;
            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => DetailOf(peer));
            var pushed = peer.LastSentId;
            var model = ModelWithOneComposition();

            _dispatcher.Post(() =>
            {
                _target.Inner.Model = model;
                peer.SendMessage(new MessageRemoveItem(Guid.NewGuid(), Guid.NewGuid(), 0));
            });
            await WaitUntilAsync(() => store.ReadSnapshotIdAsync().Result > pushed, detail: () => DetailOf(peer));

            var snapshot = await store.ReadSnapshotAsync();
            Assert.Equal(store.Entries[^1].Id, snapshot.StreamId);
            Assert.Equal(ProjectStateHash.Compute(model), HashOf(snapshot));
            Assert.Equal(0, peer.PendingMessages);
            Assert.Empty(_target.Inner.Applied);
            AssertEveryCallOnTheDispatcher();
        }

        // The batch waits on the dispatcher thread during the restart. It belongs to the old run, so it changes nothing.
        [Fact]
        public async Task Batch_PostedBeforeARestart_ChangesNothing()
        {
            var innerA = await StoreWithSnapshotAsync(new InMemorySyncStore(1000000));
            var storeA = new WrappingSyncStore(innerA);
            var storeB = await StoreWithSnapshotAsync(new InMemorySyncStore());
            var snapshotB = await storeB.ReadSnapshotAsync();
            var posts = 0;
            using var peer = CreateEngine(storeA, storeB);
            peer.SetDispatcher(action =>
            {
                _dispatcher.Post(action);
                Interlocked.Increment(ref posts);
            });
            // Only one tick of the heartbeat runs, so every later post is of the follower or of the restart.
            peer.Timings = Fast with { HeartbeatInterval = TimeSpan.FromSeconds(30) };
            peer.ListPeersEnabled = true;
            var applied = 0;
            peer.MessageApplied += (_, _) => Interlocked.Increment(ref applied);

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined && PeersOf(peer).Length == 1, detail: () => DetailOf(peer));
            await FlushAsync();

            using var hold = new ManualResetEventSlim();
            _dispatcher.Post(hold.Wait);
            try
            {
                var postsBefore = Volatile.Read(ref posts);
                await innerA.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
                await WaitUntilAsync(() => Volatile.Read(ref posts) > postsBefore, detail: () => DetailOf(peer));

                peer.Stop();
                peer.StartAndJoin(Options("Engine"));
            }
            finally
            {
                hold.Set();
            }

            await WaitUntilAsync(() => peer.IsJoined && peer.LastAppliedId == snapshotB.StreamId, detail: () => DetailOf(peer));
            await SettleAsync();
            Assert.Empty(_target.Inner.Applied);
            Assert.Equal(0, Volatile.Read(ref applied));
            Assert.Equal(0, peer.AppliedMessages);
            Assert.Equal(snapshotB.StreamId, peer.LastAppliedId);
            Assert.Equal(snapshotB.StreamId, peer.TailId);
            Assert.Equal(HashOf(snapshotB), ProjectStateHash.Compute(_target.Inner.Model));
            Assert.Equal(string.Empty, peer.ErrorMessage);
            AssertEveryCallOnTheDispatcher();
        }

        private SyncPeer CreateStudio(params ISyncStore[] stores) => CreatePeer(stores, isWriter: true);

        private SyncPeer CreateEngine(params ISyncStore[] stores) => CreatePeer(stores, isWriter: false);

        // Each Start takes the next store.
        private SyncPeer CreatePeer(ISyncStore[] stores, bool isWriter)
        {
            var queue = new Queue<ISyncStore>(stores);
            var peer = new SyncPeer(_target, new ControlMessenger(), _ => queue.Dequeue()) { IsWriter = isWriter, Timings = Fast };
            peer.SetDispatcher(_dispatcher.Post);
            peer.SnapshotApplied += (_, _) => _snapshotAppliedThreads.Enqueue(Environment.CurrentManagedThreadId);
            return peer;
        }

        // One entry, and a snapshot at that entry.
        private static async Task<InMemorySyncStore> StoreWithSnapshotAsync(InMemorySyncStore store)
        {
            await store.ConnectAsync(default);
            var id = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), id));
            return store;
        }

        // The phase is also NotInSync before the start check. The check has ended after its capture.
        private Task WaitForNotInSyncAsync(SyncPeer peer)
            => WaitUntilAsync(() => _target.Captures == 1 && peer.Phase == SyncPhase.NotInSync, detail: () => DetailOf(peer));

        // Every action that was posted before this call has run.
        private Task FlushAsync()
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _dispatcher.Post(done.SetResult);
            return done.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        private void AssertEveryCallOnTheDispatcher()
        {
            Assert.All(_target.Threads, thread => Assert.Equal(_dispatcher.ThreadId, thread));
            Assert.All(_snapshotAppliedThreads, thread => Assert.Equal(_dispatcher.ThreadId, thread));
            Assert.Equal(_target.Inner.SnapshotsApplied, _snapshotAppliedThreads.Count);
        }

        private static string HashOf(Snapshot snapshot) => ProjectStateHash.Compute(ModelOf(snapshot));

        private static string DetailOf(SyncPeer peer)
            => $"status={peer.Status} last={peer.LastAppliedId} error={peer.ErrorMessage}";
    }
}
