// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The writer: the push of the studio, the order of the outgoing queue, and an engine that sends nothing. The store is in memory. Peers apply inline, because no dispatcher is set.
    public class SyncPeerSendTests
    {
        [Fact]
        public async Task Engine_SendMessage_AppendsNothing()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));

            Assert.Equal(0, peer.PendingMessages);
            Assert.Empty(store.Entries);
        }

        [Fact]
        public async Task Engine_PushAsync_SetsErrorAndAppendsNothing()
        {
            var store = new InMemorySyncStore();
            var target = new RecordingSyncTarget();
            using var peer = CreatePeer(target, store, isWriter: false);
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.IsJoined);

            await peer.PushAsync();

            Assert.Equal("This peer does not write.", peer.ErrorMessage);
            Assert.Empty(store.Entries);
        }

        [Fact]
        public async Task Push_WritesSnapshotAppendsEntryTrims_AndRunningPeerApplies()
        {
            var store = new InMemorySyncStore();
            var targetA = new RecordingSyncTarget();
            var targetB = new RecordingSyncTarget();
            using var a = CreatePeer(targetA, store);
            using var b = CreatePeer(targetB, store);
            a.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => a.IsJoined);
            b.StartAndJoin(Options("B"));
            await WaitUntilAsync(() => b.IsJoined);

            for (var i = 0; i < 3; i++)
                a.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await WaitUntilAsync(() => targetB.Applied.Count == 3);

            targetA.Model = ModelWithOneComposition();
            await a.PushAsync();
            await WaitUntilAsync(() => targetB.SnapshotsApplied == 2);

            var snapshot = await store.ReadSnapshotAsync();
            Assert.Single(store.Entries);
            Assert.Equal(store.Entries[0].Id, snapshot.StreamId);
            Assert.Equal(ProjectStateHash.Compute(targetA.Model), ProjectStateHash.Compute(targetB.Model));
            await WaitUntilAsync(() => b.LastAppliedId == a.LastAppliedId);
        }

        [Fact]
        public async Task SendMessage_OfManyEdits_KeepsTheOrder()
        {
            var store = new InMemorySyncStore();
            var targetA = new RecordingSyncTarget();
            var targetB = new RecordingSyncTarget();
            using var a = CreatePeer(targetA, store);
            using var b = CreatePeer(targetB, store);
            a.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => a.IsJoined);
            b.StartAndJoin(Options("B"));
            await WaitUntilAsync(() => b.IsJoined);

            var ids = Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToArray();
            foreach (var id in ids)
                a.SendMessage(new MessageOnClick(id));
            await WaitUntilAsync(() => targetB.Applied.Count == 100);

            Assert.Equal(ids, targetB.Applied.Select(m => m.ID));
        }

        [Fact]
        public async Task Push_WhileEditsAreQueued_LandsAfterTheEntryInFlightAndDropsTheRest()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            using var peer = CreatePeer(target, store);
            peer.StartAndJoin(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined);

            var gate = new StoreGate();
            store.BeforeAppend = gate.Hold;

            var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
            foreach (var id in ids)
                peer.SendMessage(new MessageOnClick(id));
            await WaitUntilAsync(() => gate.IsReached);
            var writes = store.WriteSnapshotCalls;

            var push = peer.PushAsync();
            await SettleAsync();
            Assert.Equal(writes, store.WriteSnapshotCalls);

            store.BeforeAppend = null;
            gate.Release();
            await push;
            await WaitUntilAsync(() => peer.PendingMessages == 0, 15000, () => $"pending={peer.PendingMessages}");

            // The push trimmed to its own entry. The one in flight came before it, the rest never came.
            Assert.Single(inner.Entries);
            Assert.Equal(inner.Entries[0].Id, peer.LastSentId);
            Assert.True(peer.IsInSync);
        }

        // Only the append of the edit is held. A push that does not wait for it lands before the edit.
        [Fact]
        public async Task Push_DuringAnAppend_WaitsForIt()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            using var peer = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store);
            peer.StartAndJoin(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined);
            var gate = HoldTheNextAppend(store);
            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await WaitUntilAsync(() => gate.IsReached);

            var push = peer.PushAsync();
            await SettleAsync();
            Assert.False(push.IsCompleted);
            Assert.Single(inner.Entries);

            gate.Release();
            await push;

            var entry = Assert.Single(inner.Entries);
            var snapshot = await inner.ReadSnapshotAsync();
            Assert.Equal(entry.Id, snapshot.StreamId);
            Assert.Equal(entry.Id, peer.LastSentId);
        }

        [Fact]
        public async Task Pull_DuringAnAppend_WaitsForIt()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            using var peer = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store);
            peer.StartAndJoin(Options("Studio"));
            await WaitUntilAsync(() => peer.IsJoined);
            var gate = HoldTheNextAppend(store);
            var reads = store.SnapshotReadCalls;
            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await WaitUntilAsync(() => gate.IsReached);

            var pull = peer.JoinAsync();
            await SettleAsync();
            Assert.False(pull.IsCompleted);
            Assert.Equal(reads, store.SnapshotReadCalls);

            gate.Release();
            await pull;

            Assert.Equal(reads + 1, store.SnapshotReadCalls);
            Assert.Equal(2, inner.Entries.Count);
            Assert.Equal(inner.Entries[^1].Id, peer.LastAppliedId);
            Assert.True(peer.IsJoined);
        }

        [Fact]
        public async Task Edit_DuringAPush_GoesOutAfterTheProject()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var messenger = CreateMessenger();
            using var studio = CreateStudio(store, messenger);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);

            await AssertAnEditDuringAPushComesAfterAsync(studio, messenger, store, inner);
        }

        [Fact]
        public async Task Edit_DuringAPushFromNotInSync_GoesOutAfterTheProject()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var messenger = CreateMessenger();
            using var studio = CreateStudio(store, messenger);
            await StartNotInSyncAsync(studio, inner);

            await AssertAnEditDuringAPushComesAfterAsync(studio, messenger, store, inner);
        }

        [Fact]
        public async Task Edit_DuringAPushThatFails_IsNotSent()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var messenger = CreateMessenger();
            using var studio = CreateStudio(store, messenger);
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.IsJoined);

            var gate = new StoreGate();
            store.BeforeAppend = async () =>
            {
                await gate.Hold();
                throw new TimeoutException("The append failed.");
            };
            var push = studio.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);
            store.BeforeAppend = null;
            messenger.SendMessage(new MessageOnClick(Guid.NewGuid()));
            gate.Release();
            await push;
            await SettleAsync();

            Assert.Equal(SyncPhase.NotInSync, studio.Phase);
            Assert.True(messenger.IsPeerGateClosed);
            Assert.Equal(1, studio.PendingMessages);
            Assert.Single(inner.Entries);

            await studio.PushAsync();
            await WaitUntilAsync(() => studio.PendingMessages == 0);

            Assert.IsType<MessageProjectSnapshot>(PayloadOf(Assert.Single(inner.Entries)));
        }

        [Fact]
        public async Task Stop_DuringAPushFromNotInSync_ClosesTheGate()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            var messenger = CreateMessenger();
            using var studio = CreateStudio(store, messenger);
            await StartNotInSyncAsync(studio, inner);
            var gate = HoldTheNextAppend(store);
            var push = studio.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);
            Assert.False(messenger.IsPeerGateClosed);

            studio.Stop();

            Assert.True(messenger.IsPeerGateClosed);
            gate.Release();
            await push;
            Assert.True(messenger.IsPeerGateClosed);
        }

        private static SyncPeer CreateStudio(WrappingSyncStore store, ControlMessenger messenger)
        {
            var studio = CreatePeer(new RecordingSyncTarget { Model = ModelWithOneComposition() }, store, messenger);
            messenger.Register(studio);
            return studio;
        }

        private static async Task StartNotInSyncAsync(SyncPeer studio, InMemorySyncStore store)
        {
            await WriteEntryAndSnapshotAsync(store, ModelWithOneComposition());
            studio.Start(Options("Studio"));
            await WaitUntilAsync(() => studio.Phase == SyncPhase.NotInSync, detail: () => $"status={studio.Status}");
        }

        private static async Task AssertAnEditDuringAPushComesAfterAsync(SyncPeer studio, ControlMessenger messenger, WrappingSyncStore store, InMemorySyncStore inner)
        {
            var edit = Guid.NewGuid();
            var gate = HoldTheNextAppend(store);
            var push = studio.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);

            messenger.SendMessage(new MessageOnClick(edit));
            await SettleAsync();
            Assert.Single(inner.Entries);

            gate.Release();
            await push;
            await WaitUntilAsync(() => inner.Entries.Count == 2 && studio.IsInSync, detail: () => $"status={studio.Status} entries={inner.Entries.Count}");

            Assert.IsType<MessageProjectSnapshot>(PayloadOf(inner.Entries[0]));
            Assert.Equal(edit, PayloadOf(inner.Entries[1]).ID);
        }

        private static IMessage PayloadOf(StreamEntry entry)
            => MessagePackSerialization.Deserialize<MessageEnvelope>(new ReadOnlyMemory<byte>(entry.Envelope)).Payload;

        private static StoreGate HoldTheNextAppend(WrappingSyncStore store)
        {
            var gate = new StoreGate();
            var appends = 0;
            store.BeforeAppend = () =>
            {
                if (Interlocked.Increment(ref appends) == 1)
                    return gate.Hold();

                return Task.CompletedTask;
            };
            return gate;
        }
    }
}
