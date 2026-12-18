// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // Recovery of a follower after a gap in the stream, and the store check that sees the same gap. The store is in memory. Peers apply inline, because no dispatcher is set.
    public class SyncPeerRecoveryTests
    {
        [Fact]
        public async Task Recovery_AfterStreamTrimmedPastOwnPosition_ReappliesSnapshot()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            var model = ModelWithOneComposition();
            var tail = await WriteTrimmedGapAsync(inner, model);
            store.SetFail(false);

            await WaitUntilAsync(() => target.SnapshotsApplied == 1, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Equal(tail, peer.LastAppliedId);
            Assert.Empty(target.Applied);
            await WaitUntilAsync(() => peer.IsConnected);
        }

        [Fact]
        public async Task Recovery_ASnapshotOfANewerProtocol_SetsUpdateNeededAndLeavesTheJoinedState()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store);
            peer.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            var tail = await WriteTrimmedGapAsync(inner, ModelWithOneComposition(), SyncProtocol.Version + 1);
            store.SetFail(false);

            await WaitUntilAsync(() => peer.Phase == SyncPhase.UpdateNeeded, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            Assert.False(peer.IsJoined);

            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await SettleAsync();

            Assert.DoesNotContain(inner.Entries, entry => entry.Id > tail);
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Equal(SyncPhase.UpdateNeeded, peer.Phase);
        }

        [Fact]
        public async Task Recovery_ASnapshotOfAnOlderProtocol_LeavesTheJoinedStateAndJoinsAfterAPush()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, store, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !engine.IsConnected && store.FailedReads > 0);
            await WriteTrimmedGapAsync(inner, ModelWithOneComposition(), SyncProtocol.Version - 1);
            store.SetFail(false);

            await WaitUntilAsync(() => engine.Phase == SyncPhase.OlderStore, 15000, () => $"status={engine.Status} last={engine.LastAppliedId}");
            await SettleAsync();
            Assert.False(engine.IsJoined);
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Empty(target.Applied);

            using var studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, inner);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.OlderStore);
            await studio.PushAsync();
            await WaitUntilAsync(() => engine.IsJoined, detail: () => $"status={engine.Status} error={engine.ErrorMessage}");

            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Empty(target.Applied);
        }

        // The writer gives up no own edit: it leaves the joined state and can push again.
        [Fact]
        public async Task Rejoin_OfAStudioOnASnapshotOfAnOlderProtocol_LeavesTheJoinedState()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var studio = CreatePeer(target, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);

            await store.WriteSnapshotAsync(OlderSnapshotOf(ModelWithOneComposition(), await store.ReadTailAsync()));
            await studio.JoinAsync();

            Assert.False(studio.IsJoined);
            Assert.Equal(SyncPhase.OlderStore, studio.Phase);
            Assert.Equal(0, target.SnapshotsApplied);

            await studio.PushAsync();
            Assert.True(studio.IsJoined);
        }

        // A snapshot apply on a real project clears the compositions through the manager, which
        // sends one remove message per composition. B writes, so an unblocked apply
        // would put those messages into the stream and delete the compositions of every peer.
        [Fact]
        public async Task Pull_OnRealProjectAfterAGap_AppliesSnapshotWithoutWritingToTheStream()
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            var messenger = provider.GetRequiredService<ControlMessenger>();
            var inner = new InMemorySyncStore();
            var storeB = new WrappingSyncStore(inner);
            var targetB = provider.GetRequiredService<ISyncTarget>();
            using var b = CreatePeer(targetB, storeB, messenger);
            messenger.Register(b);

            // The peer blocks sending until it joins, so this composition stays local.
            project.CompositionManager.AddItem(typeof(Composition));
            b.Start(Options("B"));
            await WaitUntilAsync(() => b.IsJoined);

            var targetA = new RecordingSyncTarget();
            using var a = CreatePeer(targetA, inner, isWriter: false);
            a.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => a.IsJoined);

            storeB.SetFail(true);
            await WaitUntilAsync(() => !b.IsConnected && storeB.FailedReads > 0);
            var model = ModelWithOneComposition();
            var tail = await WriteTrimmedGapAsync(inner, model);
            storeB.SetFail(false);

            await WaitUntilAsync(() => b.Phase == SyncPhase.NotInSync, 15000, () => $"status={b.Status} last={b.LastAppliedId}");
            await b.JoinAsync();

            Assert.Equal(tail, b.LastAppliedId);
            var composition = Assert.Single(project.CompositionManager.ManagerData.Items);
            Assert.Equal(((IItemModel)model.CompositionManager.ManagerData.Items[0]).ID, composition.ID);

            await SettleAsync();
            Assert.DoesNotContain(targetA.Applied, m => m is MessageRemoveItem || m is MessageAddItem);
            // A is not a writer, so an entry after the snapshot position could only come from B.
            Assert.DoesNotContain(inner.Entries, entry => entry.Id > tail);
        }

        [Fact]
        public async Task Recovery_WhenTheStreamStillHoldsTheOwnPosition_ReplaysWithoutTheSnapshot()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store);
            peer.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var model = ModelWithOneComposition();
            await inner.WriteSnapshotAsync(SnapshotOf(model, tail));
            store.SetFail(false);

            await WaitUntilAsync(() => target.Applied.Count == 2, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Equal(tail, peer.LastAppliedId);
        }

        // The store check sees the gap of an outage that the follower recovery already handles. Only
        // one of the two may rebuild the state.
        [Fact]
        public async Task Recovery_WhileTheStoreCheckSeesTheSameGap_AppliesTheSnapshotOnce()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            var tail = await WriteTrimmedGapAsync(inner, ModelWithOneComposition());

            // Holds the recovery open over two store check intervals.
            var gate = new StoreGate();
            store.BeforeReadSnapshot = gate.Hold;
            store.SetFail(false);
            await WaitUntilAsync(() => gate.IsReached, 15000, () => $"status={peer.Status}");

            await Task.Delay(300);
            gate.Release();
            await WaitUntilAsync(() => peer.LastAppliedId == tail, 5000, () => $"status={peer.Status} last={peer.LastAppliedId}");

            // Gives a second apply the time to appear.
            await SettleAsync();

            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(tail, peer.LastAppliedId);
        }

        // The store check waits until the recovery has begun, so it must leave the gap to the recovery.
        [Fact]
        public async Task StoreCheck_DuringAFollowerRecovery_StartsNoJoin()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined && peer.Phase == SyncPhase.Connected);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            var tail = await WriteTrimmedGapAsync(inner, ModelWithOneComposition());
            var joins = 0;
            peer.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SyncPeer.Phase) && peer.Phase == SyncPhase.Joining)
                    Interlocked.Increment(ref joins);
            };

            var recovery = new StoreGate();
            var storeCheck = new StoreGate();
            store.BeforeReadSnapshot = recovery.Hold;
            store.BeforeReadTail = storeCheck.Hold;
            store.SetFail(false);
            await WaitUntilAsync(() => recovery.IsReached && storeCheck.IsReached, detail: () => $"status={peer.Status}");
            var reads = store.OldestReadCalls;
            storeCheck.Release();
            await WaitUntilAsync(() => store.OldestReadCalls > reads, detail: () => $"status={peer.Status}");
            await SettleAsync();

            recovery.Release();
            await WaitUntilAsync(() => peer.LastAppliedId == tail, detail: () => $"status={peer.Status} last={peer.LastAppliedId}");
            await SettleAsync();

            Assert.Equal(0, Volatile.Read(ref joins));
            Assert.Equal(1, target.SnapshotsApplied);
            Assert.True(peer.IsInSync);
        }

        // The other order: the store check starts the re-join before the recovery sets its flag. The
        // join then waits for the follower, which applies the snapshot. Only one rebuild may run.
        [Fact]
        public async Task StoreCheckJoin_DuringAFollowerRecovery_AppliesTheSnapshotOnce()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => !peer.IsConnected && store.FailedReads > 0);
            var model = ModelWithOneComposition();
            var tail = await WriteTrimmedGapAsync(inner, model);

            // Holds the recovery in its snapshot read, so a store check can see the same gap.
            var gate = new StoreGate();
            store.BeforeReadSnapshot = gate.Hold;
            store.SetFail(false);
            await WaitUntilAsync(() => gate.IsReached, 15000,
                () => $"status={peer.Status} last={peer.LastAppliedId} tail={tail} failed=[{store.FailedSummary}] snapshotsApplied={target.SnapshotsApplied}");

            await Task.Delay(300);
            gate.Release();
            await WaitUntilAsync(() => peer.LastAppliedId == tail, 5000, () => $"status={peer.Status} last={peer.LastAppliedId}");

            // Gives a second apply the time to appear.
            await SettleAsync();

            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Equal(tail, peer.LastAppliedId);
        }

        // The re-join of the store check waits for the follower in StopFollowerAsync. The follower
        // moves the peer to the snapshot position while it waits, so the join has nothing to adopt.
        [Fact]
        public async Task StoreCheckJoin_WhenTheFollowerReachedTheSnapshot_DoesNotApplyItAgain()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            // Holds the entry that the follower found. The peer stays behind the snapshot, so the
            // store check sees a gap and starts the re-join.
            var gate = new StoreGate();
            store.AfterReadBlocking = gate.Hold;

            var model = ModelWithOneComposition();
            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await inner.WriteSnapshotAsync(SnapshotOf(model, tail));

            // The store check reads the oldest entry only for a gap check. The join starts right after it.
            await WaitUntilAsync(() => store.OldestReadCalls > 0, 15000, () => $"status={peer.Status}");
            await Task.Delay(300);
            gate.Release();

            await WaitUntilAsync(() => peer.LastAppliedId == tail, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            await SettleAsync();

            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Single(target.Applied);
            Assert.True(peer.IsJoined);
        }

        // A follower can pause without a store error: the process is suspended, or the machine
        // sleeps with a socket that survives. Its read then returns the entries after the trim
        // point. An apply of those entries would move the peer past the gap and hide it.
        [Fact]
        public async Task Follower_AfterALongPause_ChecksTheGap()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.FollowerStalePause = TimeSpan.FromMilliseconds(300);

            var gate = new StoreGate();
            store.BeforeReadBlocking = gate.Hold;

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status}");
            await WaitUntilAsync(() => gate.IsReached, 15000, () => $"status={peer.Status}");

            var model = ModelWithOneComposition();
            var tail = await WriteTrimmedGapAsync(inner, model);

            // Longer than the stale pause of the follower.
            await Task.Delay(500);
            gate.Release();

            await WaitUntilAsync(() => target.SnapshotsApplied == 1, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Equal(tail, peer.LastAppliedId);
            Assert.Empty(target.Applied);
        }

        // The store checks once before the gap, so only the follower can find it.
        [Fact]
        public async Task Follower_PausedInsideARead_ChecksTheGapBeforeItApplies()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.Timings = Fast with { StoreCheckInterval = TimeSpan.FromSeconds(30), StalePause = TimeSpan.FromMilliseconds(100) };
            peer.ListPeersEnabled = true;
            var gate = new StoreGate();
            store.BeforeReadBlocking = gate.Hold;

            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => gate.IsReached && PeersOf(peer).Length == 1, detail: () => $"status={peer.Status}");

            var model = ModelWithOneComposition();
            var tail = await WriteTrimmedGapAsync(inner, model);

            // Longer than the stale pause.
            await Task.Delay(200);
            gate.Release();

            await WaitUntilAsync(() => peer.LastAppliedId == tail, detail: () => $"status={peer.Status} last={peer.LastAppliedId}");
            await SettleAsync();
            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Empty(target.Applied);
        }

        // A long apply is a pause before the next read. The entries after it can hide a gap.
        [Fact]
        public async Task Follower_PausedBeforeARead_ChecksTheGapBeforeItReads()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget();
            using var dispatcher = new SingleThreadDispatcher();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.SetDispatcher(dispatcher.Post);
            peer.Timings = Fast with { StoreCheckInterval = TimeSpan.FromSeconds(30), StalePause = TimeSpan.FromMilliseconds(100) };
            peer.ListPeersEnabled = true;
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined && PeersOf(peer).Length == 1, detail: () => $"status={peer.Status}");

            // The apply of the first message waits on the dispatcher thread.
            using var applying = new ManualResetEventSlim();
            using var hold = new ManualResetEventSlim();
            peer.MessageApplied += (_, _) =>
            {
                applying.Set();
                hold.Wait();
            };

            var first = new MessageOnClick(Guid.NewGuid());
            var model = ModelWithOneComposition();
            StreamPosition tail;
            try
            {
                await store.AppendAsync(Envelope("other", first));
                await WaitUntilAsync(() => applying.IsSet);

                tail = await WriteTrimmedGapAsync(store, model);

                // Longer than the stale pause.
                await Task.Delay(200);
            }
            finally
            {
                hold.Set();
            }

            await WaitUntilAsync(() => peer.LastAppliedId == tail, detail: () => $"status={peer.Status} last={peer.LastAppliedId}");
            await SettleAsync();
            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Equal(first, Assert.Single(target.Applied));
        }

        // The oldest entry tells a gap from a lag. A joined peer is at or above the snapshot, so an
        // idle store check must not read it. Every read of it costs one payload on every engine.
        [Fact]
        public async Task StoreCheck_WhileIdle_ReadsTheOldestEntryOnlyWhenTheSnapshotIsAhead()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status}");

            // A few store check intervals. An idle store check has the time to read the oldest entry.
            await Task.Delay(500);
            Assert.Equal(0, store.OldestReadCalls);

            // The follower waits here, so only a store check can read the oldest entry of the gap.
            var gate = new StoreGate();
            store.BeforeReadBlocking = gate.Hold;
            await WaitUntilAsync(() => gate.IsReached, 15000, () => $"status={peer.Status}");

            var tail = await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var model = ModelWithOneComposition();
            await inner.WriteSnapshotAsync(SnapshotOf(model, tail));
            await inner.TrimAsync(tail, tail);

            await WaitUntilAsync(() => store.OldestReadCalls > 0, 15000, () => $"status={peer.Status}");
            // The join after the gap stops the follower first.
            await Task.Delay(300);
            gate.Release();

            await WaitUntilAsync(() => target.SnapshotsApplied == 1, 15000, () => $"status={peer.Status} last={peer.LastAppliedId}");
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Equal(tail, peer.LastAppliedId);
        }

        // An outage grows the recovery backoff. Without the wake the peer reads nothing for the rest
        // of that wait, although the store is back.
        [Fact]
        public async Task Reconnect_DuringAFollowerRecovery_ReadsAtOnce()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store);
            // A backoff that is longer than the wait of the assertion. With the short one the
            // follower would read again by itself, and the test would say nothing about the wake.
            peer.Timings = Fast with { MinBackoff = TimeSpan.FromSeconds(2), MaxBackoff = TimeSpan.FromSeconds(2) };
            peer.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => peer.IsJoined);

            store.SetFail(true);
            await WaitUntilAsync(() => store.FailedCalls >= 3, 5000, () => $"failed={store.FailedCalls}");

            // The store check fails too, so the count alone does not say how long the follower waits.
            // After this delay the follower sleeps in its backoff.
            await Task.Delay(300);

            store.SetFail(false);
            await inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));

            await WaitUntilAsync(() => target.Applied.Count > 0, 500,
                () => $"applied={target.Applied.Count} status={peer.Status} lastApplied={peer.LastAppliedId}");
        }

        [Fact]
        public async Task Push_ThatFailsInAnOutage_ReachesTheEngineAfterTheReconnect()
        {
            var store = new InMemorySyncStore();
            var studioTarget = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            var engineTarget = new RecordingSyncTarget();
            using var studio = CreatePeer(studioTarget, store);
            using var engine = CreatePeer(engineTarget, store, isWriter: false);
            await JoinBothAsync(studio, engine);

            await PushInAnOutageAsync(studio, studioTarget, store);
            store.SimulateReconnect();

            await WaitForModelAsync(engineTarget, studioTarget.Model, studio);
            await WaitUntilAsync(() => studio.ErrorMessage.Length == 0);

            // The follower of the Studio runs again.
            var click = new MessageOnClick(Guid.NewGuid());
            await store.AppendAsync(Envelope("other", click));
            await WaitUntilAsync(() => studioTarget.Applied.OfType<MessageOnClick>().Any(message => message.ID == click.ID));
        }

        [Fact]
        public async Task Push_ThatFailsInAnOutage_CarriesTheEditsAfterIt()
        {
            var store = new InMemorySyncStore();
            var studioTarget = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            var engineTarget = new RecordingSyncTarget();
            using var studio = CreatePeer(studioTarget, store);
            using var engine = CreatePeer(engineTarget, store, isWriter: false);
            await JoinBothAsync(studio, engine);

            await PushInAnOutageAsync(studio, studioTarget, store);
            studioTarget.Model = ModelWithOneComposition();
            studio.SendMessage(new MessageOnClick(Guid.NewGuid()));
            store.SimulateReconnect();

            await WaitForModelAsync(engineTarget, studioTarget.Model, studio);
            await WaitUntilAsync(() => studio.PendingMessages == 0 && studio.IsInSync);
        }

        [Fact]
        public async Task Push_ThatFailsBeforeAStopAndAStart_IsNotRepeated()
        {
            var store = new InMemorySyncStore();
            var studioTarget = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var studio = CreatePeer(studioTarget, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);
            var tail = studio.TailId;

            await PushInAnOutageAsync(studio, studioTarget, store);
            studio.Stop();
            await studio.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.NotInSync);

            store.SimulateDisconnect();
            store.SimulateReconnect();
            await SettleAsync();

            Assert.Equal(tail, await store.ReadTailAsync());
            Assert.Equal(SyncPhase.NotInSync, studio.Phase);
        }

        [Fact]
        public async Task Push_ThatEndsWellAfterAReconnect_IsSentOnce()
        {
            var store = new WrappingSyncStore(new InMemorySyncStore());
            using var studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);
            var sent = studio.SentMessages;

            // The reconnect comes while the push runs.
            var gate = new StoreGate();
            store.BeforeAppend = gate.Hold;
            var push = studio.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);
            store.SetFail(true);
            store.SetFail(false);
            await gate.ReleaseAndSettleAsync();
            await push;

            // The reconnect comes after the push.
            store.SetFail(true);
            store.SetFail(false);
            await SettleAsync();

            Assert.True(studio.IsJoined);
            Assert.Equal(sent + 1, studio.SentMessages);
        }

        [Fact]
        public async Task Push_ThatFailsWhileConnected_IsNotInSync()
        {
            var store = new WrappingSyncStore(new InMemorySyncStore());
            using var studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);

            await FailAPushAsync(studio, store);
            await SettleAsync();

            Assert.Equal(SyncPhase.NotInSync, studio.Phase);
            Assert.False(studio.IsJoined);
            Assert.True(studio.CanPull);
            Assert.Equal("The append failed.", studio.ErrorMessage);
        }

        [Fact]
        public async Task Push_ThatFailsOverAnOlderStore_StaysOlder()
        {
            var inner = new InMemorySyncStore();
            await WriteEntryAndSnapshotAsync(inner, ModelWithOneComposition(), SyncProtocol.Version - 1);
            var store = new WrappingSyncStore(inner);
            using var studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.OlderStore);

            await FailAPushAsync(studio, store);
            await SettleAsync();

            Assert.Equal(SyncPhase.OlderStore, studio.Phase);
            Assert.False(studio.CanPull);
        }

        [Fact]
        public async Task Push_AfterAPushThatFailed_Joins()
        {
            var store = new WrappingSyncStore(new InMemorySyncStore());
            var studioTarget = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            var engineTarget = new RecordingSyncTarget();
            using var studio = CreatePeer(studioTarget, store);
            using var engine = CreatePeer(engineTarget, store, isWriter: false);
            await JoinBothAsync(studio, engine);

            studioTarget.Model = ModelWithOneComposition();
            await FailAPushAsync(studio, store);
            Assert.False(studio.IsJoined);

            await studio.PushAsync();

            Assert.True(studio.IsJoined);
            Assert.Empty(studio.ErrorMessage);
            await WaitForModelAsync(engineTarget, studioTarget.Model, studio);
        }

        [Fact]
        public async Task Rejoin_OfAnEngineThatFailsHalfway_StillGetsTheNextEdit()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, store, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined);

            // The re-join applies the snapshot, then its replay fails.
            store.BeforeReadRange = () => throw new TimeoutException("The replay failed.");
            await RejoinAfterATrimmedGapAsync(store, inner, ModelWithOneComposition());
            await WaitUntilAsync(() => engine.ErrorMessage == "The replay failed.", detail: () => $"status={engine.Status}");
            store.BeforeReadRange = null;

            var click = new MessageOnClick(Guid.NewGuid());
            await inner.AppendAsync(Envelope("other", click));

            await WaitUntilAsync(() => target.Applied.OfType<MessageOnClick>().Any(message => message.ID == click.ID),
                detail: () => $"status={engine.Status} last={engine.LastAppliedId}");
            Assert.Equal(1, target.SnapshotsApplied);
        }

        // The entry at the trim point is in the stream. A read of it would skip the trimmed edit.
        [Fact]
        public async Task Rejoin_ThatFailsBeforeTheSnapshot_AppliesTheSnapshotLater()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, store, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined);

            var fails = 2;
            store.BeforeReadSnapshot = () => Interlocked.Decrement(ref fails) >= 0
                ? throw new TimeoutException("The snapshot read failed.")
                : Task.CompletedTask;
            var model = ModelWithOneComposition();
            var tail = await RejoinAfterATrimmedGapAsync(store, inner, model);

            await WaitUntilAsync(() => engine.LastAppliedId == tail && engine.Phase == SyncPhase.Connected,
                detail: () => $"status={engine.Status} last={engine.LastAppliedId}");
            Assert.Equal(1, target.SnapshotsApplied);
            Assert.Equal(ProjectStateHash.Compute(model), ProjectStateHash.Compute(target.Model));
            Assert.Empty(target.Applied);
        }

        // The follower waits in its read, so the store check finds the gap and starts the re-join.
        private static async Task<StreamPosition> RejoinAfterATrimmedGapAsync(WrappingSyncStore store, InMemorySyncStore inner, ProjectModel model)
        {
            var gate = new StoreGate();
            store.BeforeReadBlocking = gate.Hold;
            await WaitUntilAsync(() => gate.IsReached);
            store.BeforeReadBlocking = null;

            var reads = store.OldestReadCalls;
            var tail = await WriteTrimmedGapAsync(inner, model);
            await WaitUntilAsync(() => store.OldestReadCalls > reads);

            // Gives the re-join the time to cancel the read.
            await Task.Delay(300);
            gate.Release();
            return tail;
        }

        // The Studio pushes its model to the empty store, then the engine joins.
        private static async Task JoinBothAsync(SyncPeer studio, SyncPeer engine)
        {
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined);
        }

        // The store stays connected, but the append of the push fails.
        private static async Task FailAPushAsync(SyncPeer studio, WrappingSyncStore store)
        {
            store.BeforeAppend = () => throw new TimeoutException("The append failed.");
            await studio.PushAsync();
            store.BeforeAppend = null;
        }

        // The Studio opens another project while the store is away.
        private static async Task PushInAnOutageAsync(SyncPeer studio, RecordingSyncTarget target, InMemorySyncStore store)
        {
            store.SimulateDisconnect("The server is gone.");
            target.Model = ModelWithOneComposition();
            await studio.PushAsync();
            Assert.True(studio.IsJoined);
        }

        private static Task WaitForModelAsync(RecordingSyncTarget target, ProjectModel model, SyncPeer studio)
        {
            var expected = ProjectStateHash.Compute(model);
            return WaitUntilAsync(() => ProjectStateHash.Compute(target.Model) == expected,
                detail: () => $"status={studio.Status} error={studio.ErrorMessage}");
        }
    }
}
