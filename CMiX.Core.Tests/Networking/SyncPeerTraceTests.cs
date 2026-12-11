// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Store;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The order of the store calls, the target calls, the property changes and the events, as the peer guarantees it.
    // The store is in memory, the dispatcher has its own thread, and the store check is silent.
    public sealed class SyncPeerTraceTests : IDisposable
    {
        private const string OlderStoreOfTheEngine = "The data in Redis comes from an older CMiX. The engine waits until the Studio pushes.";
        private const string OlderStoreOfTheStudio = "The data in Redis comes from an older CMiX. Push replaces it with the open project.";

        private readonly SingleThreadDispatcher _dispatcher = new();
        private readonly ControlMessenger _messenger = new();
        private readonly SyncTrace _trace = new();
        private readonly TracingSyncTarget _target;

        public SyncPeerTraceTests() => _target = new TracingSyncTarget(_trace);

        public void Dispose() => _dispatcher.Dispose();

        [Fact]
        public async Task Start_OfTheStudioOnAnEmptyStore_PushesInOrder()
        {
            using var peer = CreateStudio(new InMemorySyncStore());

            peer.Start(Options("Studio"));
            await WaitForLineAsync("Phase=Connected");

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Checking",
                "store ReadSnapshot",
                "store ReadTail",
                "Phase=NotInSync",
                "Phase=Pushing",
                "target Capture",
                "store Append 1-0",
                "store WriteSnapshot 1-0",
                "store Trim 1-0",
                "LastSentId=1-0",
                "LastAppliedId=1-0",
                "TailId=1-0",
                "SentMessages=1",
                "IsJoined=True, gate open",
                "Phase=Connected");
        }

        // The applied count grows with the messages only, not with the snapshot of the join.
        [Fact]
        public async Task Join_OfTheEngine_AppliesTheSnapshotThenTheTail()
        {
            var store = await StoreWithSnapshotAsync();
            await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.AppendAsync(Envelope("other", RemoveMessage()));
            using var peer = CreateEngine(store);

            peer.StartAndJoin(Options("Engine"));
            await WaitForLineAsync("Phase=Connected");

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Joining",
                "store ReadSnapshot",
                "store ReadTail",
                "target ApplySnapshot",
                "event SnapshotApplied at 0-0",
                "LastAppliedId=1-0",
                "TailId=1-0",
                "store ReadRange after 1-0",
                "target Apply MessageOnClick",
                "AppliedMessages=1",
                "LastAppliedId=2-0",
                "TailId=2-0",
                "event MessageApplied MessageOnClick at 2-0",
                "target Apply MessageRemoveItem",
                "AppliedMessages=2",
                "LastAppliedId=3-0",
                "TailId=3-0",
                "event MessageApplied MessageRemoveItem at 3-0",
                "store ReadRange after 3-0",
                "IsJoined=True, gate open",
                "Phase=Connected");
        }

        [Fact]
        public async Task Pull_AfterNotInSync_JoinsInOrder()
        {
            using var peer = CreateStudio(await StoreWithSnapshotAsync());
            await StartNotInSyncAsync(peer);
            peer.ErrorMessage = "An old error.";
            _trace.Clear();

            await peer.JoinAsync();

            AssertLines(_trace.Lines,
                "Phase=Joining",
                "store ReadSnapshot",
                "store ReadTail",
                "target ApplySnapshot",
                "event SnapshotApplied at 0-0",
                "LastAppliedId=1-0",
                "TailId=1-0",
                "store ReadRange after 1-0",
                "ErrorMessage=",
                "IsJoined=True, gate open",
                "Phase=Connected");
        }

        // The model of the push holds the queued edits, so the queue goes and only the push is appended.
        [Fact]
        public async Task Push_WithQueuedEdits_AppendsOnlyTheModel()
        {
            var store = await StoreWithSnapshotAsync();
            using var peer = CreateStudio(store);
            await StartNotInSyncAsync(peer);
            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            peer.SendMessage(RemoveMessage());
            Assert.Equal(2, peer.PendingMessages);
            AssertLines(_trace.LinesOf("event"), "event MessageSent MessageOnClick at 0-0", "event MessageSent MessageRemoveItem at 0-0");
            _trace.Clear();

            await peer.PushAsync();
            await WaitForLineAsync("PendingMessages=0");

            // The queue empties on its own task.
            AssertLines(_trace.LinesWithout("PendingMessages"),
                "Phase=Pushing",
                "target Capture",
                "store Append 2-0",
                "store WriteSnapshot 2-0",
                "store Trim 2-0",
                "LastSentId=2-0",
                "LastAppliedId=2-0",
                "TailId=2-0",
                "SentMessages=1",
                "IsJoined=True, gate open",
                "Phase=Connected");
            Assert.Single(store.Entries);
        }

        // The Studio starts again on its dispatcher thread.
        [Fact]
        public async Task Restart_OfAJoinedPeer_ResetsThenJoinsTheNewStore()
        {
            using var peer = CreateEngine(await StoreWithSnapshotAsync(1000), await StoreWithSnapshotAsync());
            peer.StartAndJoin(Options("Engine"));
            await WaitForLineAsync("Phase=Connected");
            _trace.Clear();

            _dispatcher.Post(() => peer.StartAndJoin(Options("Engine")));
            await WaitForLineAsync("Phase=Connected");

            AssertLines(_trace.Lines,
                "LastAppliedId=0-0",
                "TailId=0-0",
                "IsConnected=False",
                "Phase=Connecting",
                "IsJoined=False, gate closed",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Joining",
                "store ReadSnapshot",
                "store ReadTail",
                "target ApplySnapshot",
                "event SnapshotApplied at 0-0",
                "LastAppliedId=1-0",
                "TailId=1-0",
                "store ReadRange after 1-0",
                "IsJoined=True, gate open",
                "Phase=Connected");
        }

        // The gap repair of the follower counts as one applied message.
        [Fact]
        public async Task Outage_WithATrim_AppliesTheSnapshotInOrder()
        {
            var inner = await StoreWithSnapshotAsync();
            var store = new WrappingSyncStore(inner);
            using var peer = CreateEngine(store);
            peer.StartAndJoin(Options("Engine"));
            await WaitForLineAsync("Phase=Connected");

            store.SetFail(true);
            await WaitUntilAsync(() => store.FailedReads > 0);
            await WaitForLineAsync("Phase=Reconnecting");
            await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await inner.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), tail));
            await inner.TrimAsync(tail);
            _trace.Clear();
            store.SetFail(false);

            await WaitForLineAsync("AppliedMessages=1");
            await WaitForLineAsync("Phase=Connected");

            // The connection event and the follower are two tasks.
            AssertLines(_trace.LinesOf("IsConnected", "Phase", "IsJoined"), "IsConnected=True", "Phase=Connected");
            AssertLines(_trace.LinesWithout("IsConnected", "Phase", "IsJoined"),
                "store ReadSnapshotId",
                "store ReadOldest",
                "store ReadSnapshot",
                "target ApplySnapshot",
                "event SnapshotApplied at 1-0",
                "LastAppliedId=3-0",
                "TailId=3-0",
                "AppliedMessages=1");
        }

        [Fact]
        public async Task Send_OfAMessage_SetsTheSentPositionBeforeTheQueueIsEmpty()
        {
            using var peer = CreateStudio(new InMemorySyncStore());
            peer.Start(Options("Studio"));
            await WaitForLineAsync("Phase=Connected");
            _trace.Clear();

            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await WaitForLineAsync("PendingMessages=0");

            AssertLines(_trace.LinesOf("event"), "event MessageSent MessageOnClick at 1-0");
            AssertLines(_trace.LinesOf("store Append", "SentMessages", "LastSentId", "PendingMessages=0").Take(4),
                "store Append 2-0",
                "SentMessages=2",
                "LastSentId=2-0",
                "PendingMessages=0");
        }

        // The own message is in flight, so the capture waits until it is in the store and back.
        [Fact]
        public async Task Compaction_DuringAnAppend_CapturesAfterTheOwnMessageIsBack()
        {
            var store = new WrappingSyncStore(new InMemorySyncStore());
            using var peer = CreateStudio(store);
            peer.CompactionEnabled = true;
            peer.Start(Options("Studio"));
            await WaitForLineAsync("Phase=Connected");
            var gate = new StoreGate();
            store.BeforeAppend = gate.Hold;
            _trace.Clear();

            peer.SendMessage(RemoveMessage());
            await WaitUntilAsync(() => gate.IsReached);
            await SettleAsync();
            Assert.Empty(_trace.LinesOf("target", "store"));

            gate.Release();
            await WaitForLineAsync("store Trim 0-0");

            AssertLines(_trace.LinesOf("target", "store"), "store Append 2-0", "target Capture", "store WriteSnapshot 2-0", "store Trim 0-0");
            var lines = _trace.Lines.ToList();
            var capture = lines.IndexOf("target Capture");
            Assert.InRange(lines.IndexOf("LastSentId=2-0"), 0, capture);
            Assert.InRange(lines.IndexOf("LastAppliedId=2-0"), 0, capture);
            Assert.InRange(lines.IndexOf("PendingMessages=0"), 0, capture);
        }

        [Fact]
        public async Task Join_OnAnOlderStore_ReadsNoTail()
        {
            using var peer = CreateEngine(await StoreWithSnapshotAsync(0, SyncProtocol.Version - 1));

            peer.StartAndJoin(Options("Engine"));
            await WaitForLineAsync("Phase=OlderStore");
            await SettleAsync();

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Joining",
                "store ReadSnapshot",
                "ErrorMessage=" + OlderStoreOfTheEngine,
                "Phase=OlderStore");
        }

        [Fact]
        public async Task Join_OnANewerStore_ReadsNoTail()
        {
            using var peer = CreateEngine(await StoreWithSnapshotAsync(0, SyncProtocol.Version + 1));
            // The next try of the engine is after the test.
            peer.Timings = peer.Timings with { MinBackoff = TimeSpan.FromSeconds(30), MaxBackoff = TimeSpan.FromSeconds(30) };

            peer.StartAndJoin(Options("Engine"));
            await WaitForLineAsync("Phase=UpdateNeeded");
            await SettleAsync();

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Joining",
                "store ReadSnapshot",
                "Phase=UpdateNeeded");
        }

        [Fact]
        public async Task StartCheck_OnAnOlderStore_CapturesNothing()
        {
            using var peer = CreateStudio(await StoreWithSnapshotAsync(0, SyncProtocol.Version - 1));

            peer.Start(Options("Studio"));
            await WaitForLineAsync("Phase=OlderStore");
            await SettleAsync();

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Checking",
                "store ReadSnapshot",
                "store ReadTail",
                "Phase=NotInSync",
                "ErrorMessage=" + OlderStoreOfTheStudio,
                "Phase=OlderStore");
        }

        [Fact]
        public async Task StartCheck_OnATailPastTheSnapshot_CapturesNothing()
        {
            var store = await StoreWithSnapshotAsync();
            await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            using var peer = CreateStudio(store);

            peer.Start(Options("Studio"));
            await WaitUntilAsync(() => _trace.LinesOf("Phase=NotInSync").Length == 2, detail: Detail);
            await SettleAsync();

            AssertLines(_trace.Lines,
                "Phase=Connecting",
                "IsConnected=True",
                "Phase=NotInSync",
                "Phase=Checking",
                "store ReadSnapshot",
                "store ReadTail",
                "Phase=NotInSync");
        }

        private SyncPeer CreateStudio(params ISyncStore[] stores) => CreatePeer(stores, isWriter: true);

        private SyncPeer CreateEngine(params ISyncStore[] stores) => CreatePeer(stores, isWriter: false);

        // Each Start takes the next store.
        private SyncPeer CreatePeer(ISyncStore[] stores, bool isWriter)
        {
            var queue = new Queue<ISyncStore>(stores);
            var peer = new SyncPeer(_target, _messenger, _ => new TracingSyncStore(queue.Dequeue(), _trace))
            {
                IsWriter = isWriter,
                Timings = Fast with { StoreCheckInterval = TimeSpan.FromSeconds(30) }
            };
            peer.SetDispatcher(_dispatcher.Post);
            _trace.Follow(peer, _messenger);
            return peer;
        }

        // One entry, and a snapshot of another project at that entry.
        private static Task<InMemorySyncStore> StoreWithSnapshotAsync(long startMilliseconds = 0)
            => StoreWithSnapshotAsync(startMilliseconds, SyncProtocol.Version);

        private static async Task<InMemorySyncStore> StoreWithSnapshotAsync(long startMilliseconds, int protocol)
        {
            var store = new InMemorySyncStore(startMilliseconds);
            await store.ConnectAsync(default);
            var id = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), id) with { Protocol = protocol });
            return store;
        }

        // The last action of the check comes after its capture.
        private async Task StartNotInSyncAsync(SyncPeer peer)
        {
            peer.Start(Options("Studio"));
            await WaitForLineAsync("target Capture");
            await WaitUntilAsync(() => _trace.Lines[^1] == "Phase=NotInSync", detail: Detail);
        }

        private static MessageRemoveItem RemoveMessage() => new(Guid.NewGuid(), Guid.NewGuid(), 0);

        private Task WaitForLineAsync(string line) => WaitUntilAsync(() => _trace.Lines.Contains(line), detail: Detail);

        private string Detail() => string.Join(Environment.NewLine, _trace.Lines);

        private static void AssertLines(IEnumerable<string> actual, params string[] expected)
            => Assert.Equal(string.Join(Environment.NewLine, expected), string.Join(Environment.NewLine, actual));
    }
}
