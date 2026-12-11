// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Store;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Tests.Support
{
    public static class SyncWaits
    {
        // The unit tests drive an in-memory store, so they do not need the real waits. Retention and
        // CompactionDelay keep their defaults: the compaction tests set their own delay, and the
        // retention tests count on the sixty seconds. StalePause too, because one test sets its own.
        public static readonly SyncTimings Fast = SyncTimings.Default with
        {
            ReadTimeout = TimeSpan.FromMilliseconds(50),
            StoreCheckInterval = TimeSpan.FromMilliseconds(100),
            PeerTimeToLive = TimeSpan.FromMilliseconds(300),
            RetryDelay = TimeSpan.FromMilliseconds(50),
            MinBackoff = TimeSpan.FromMilliseconds(50),
            MaxBackoff = TimeSpan.FromMilliseconds(200),
            StopTimeout = TimeSpan.FromMilliseconds(500)
        };

        // One store check and one blocking read of Fast. A peer that reacts to an earlier event has done it after this store check.
        public static Task SettleAsync() => Task.Delay(Fast.StoreCheckInterval + Fast.ReadTimeout);

        public static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 5000, Func<string> detail = null)
        {
            var watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > timeoutMs)
                    throw new TimeoutException("The condition did not become true in time. " + detail?.Invoke());

                await Task.Delay(10);
            }
        }

        public static ProjectModel ModelWithOneComposition()
        {
            var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
            project.CompositionManager.AddItem(typeof(Composition));
            return (ProjectModel)project.ToModel();
        }

        // The peer list changes on a background thread, because the tests set no dispatcher.
        public static PeerInfo[] PeersOf(SyncPeer peer)
        {
            for (var attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    return peer.Peers.ToArray();
                }
                catch (Exception)
                {
                    Thread.Sleep(5);
                }
            }

            return Array.Empty<PeerInfo>();
        }

        // A snapshot of the model at the stream position, as another peer writes it.
        public static Snapshot SnapshotOf(ProjectModel model, StreamPosition id) =>
            new Snapshot(MessagePackSerialization.Serialize(model), id, "other", DateTime.UtcNow, SyncProtocol.Version);

        public static Snapshot OlderSnapshotOf(ProjectModel model, StreamPosition id) =>
            SnapshotOf(model, id) with { Protocol = SyncProtocol.Version - 1 };

        public static ProjectModel ModelOf(Snapshot snapshot) =>
            MessagePackSerialization.Deserialize<ProjectModel>(new ReadOnlyMemory<byte>(snapshot.Model));

        // Writes a project with one composition as the snapshot that an engine joins.
        public static async Task WriteProjectSnapshotAsync(InMemorySyncStore store)
        {
            await store.ConnectAsync(default);
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), StreamPosition.Zero));
        }

        // Connects the store, then writes one entry of another peer and the snapshot at that entry.
        public static Task<StreamPosition> WriteEntryAndSnapshotAsync(InMemorySyncStore store, ProjectModel model)
            => WriteEntryAndSnapshotAsync(store, model, SyncProtocol.Version);

        public static async Task<StreamPosition> WriteEntryAndSnapshotAsync(InMemorySyncStore store, ProjectModel model, int protocol)
        {
            await store.ConnectAsync(default);
            var id = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(model, id) with { Protocol = protocol });
            return id;
        }

        // Two entries of another peer, the snapshot at the second, and a trim that removes the first.
        public static Task<StreamPosition> WriteTrimmedGapAsync(InMemorySyncStore store, ProjectModel model)
            => WriteTrimmedGapAsync(store, model, SyncProtocol.Version);

        public static async Task<StreamPosition> WriteTrimmedGapAsync(InMemorySyncStore store, ProjectModel model, int protocol)
        {
            await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var tail = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(model, tail) with { Protocol = protocol });
            await store.TrimAsync(tail, tail);
            return tail;
        }

        // The gap comes while a read of the follower is held, so the store check sees it first.
        public static async Task<StreamPosition> WriteGapForTheStoreCheckAsync(WrappingSyncStore store, InMemorySyncStore inner)
        {
            var follower = new StoreGate();
            store.BeforeReadBlocking = follower.Hold;
            await WaitUntilAsync(() => follower.IsReached);
            store.BeforeReadBlocking = null;

            var reads = store.OldestReadCalls;
            var tail = await WriteTrimmedGapAsync(inner, ModelWithOneComposition());
            await WaitUntilAsync(() => store.OldestReadCalls > reads);
            await SettleAsync();
            follower.Release();
            return tail;
        }

        // Drains the queue until the peer has joined.
        public static async Task JoinAsync(SyncPeer peer, MainloopQueue queue)
        {
            var watch = Stopwatch.StartNew();
            while (!peer.IsJoined)
            {
                if (watch.ElapsedMilliseconds > 5000)
                    throw new TimeoutException("The peer did not join in time.");

                queue.Drain();
                await Task.Delay(10);
            }
        }

        public static byte[] Envelope(string sender, IMessage message) => Envelope(sender, message, SyncProtocol.Version);

        public static byte[] Envelope(string sender, IMessage message, int protocol) =>
            MessagePackSerialization.Serialize(new MessageEnvelope
            {
                SenderID = sender,
                MessageID = Guid.NewGuid(),
                Protocol = protocol,
                Payload = message
            });

        // A messenger with its own origins. A test with a provider takes the messenger of the provider.
        public static ControlMessenger CreateMessenger() => new(new ChangeOrigins());

        public static SyncPeer CreatePeer(ISyncTarget target, ISyncStore store, ControlMessenger messenger = null, bool isWriter = true)
            => new SyncPeer(target, messenger ?? CreateMessenger(), _ => store) { IsWriter = isWriter, Timings = Fast };

        public static SyncOptions Options(string name) => SyncOptions.Defaults with { PeerName = name, Role = "test" };
    }
}
