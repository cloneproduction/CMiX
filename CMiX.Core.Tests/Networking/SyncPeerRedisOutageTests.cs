using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using Xunit;
using Xunit.Abstractions;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // Drives whole peers over a private Memurai, and kills that server to make an outage. The
    // Memurai service on 6379 keeps running, so the other integration tests are not disturbed.
    [Trait("Category", "Redis")]
    public sealed class SyncPeerRedisOutageTests : IAsyncLifetime
    {
        private const string MemuraiPath = @"C:\Program Files\Memurai\memurai.exe";
        private const int Port = 6380;
        private const string SkipReason = "Memurai is not installed at " + MemuraiPath;

        private readonly ITestOutputHelper _output;
        private readonly RedisPeerHarness _peers = new(
            "cmix:test:" + Guid.NewGuid().ToString("N").Substring(0, 8), SyncOptions.Defaults with { Port = Port }, joinTimeoutMs: 15000);

        public SyncPeerRedisOutageTests(ITestOutputHelper output) => _output = output;

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => _peers.StopPeersAsync();

        private static Guid OrderedGuid(int index) => new Guid(index, 0, 0, new byte[8]);

        private static List<Guid> Clicks(RecordingSyncTarget target) =>
            target.Applied.OfType<MessageOnClick>().Select(message => message.ID).ToList();

        private async Task<(SyncPeer Studio, RecordingSyncTarget StudioTarget, SyncPeer Engine, RecordingSyncTarget EngineTarget)>
            StartPairAsync()
        {
            var studioTarget = new RecordingSyncTarget { Model = ModelWithOneComposition() };
            var studio = await _peers.StartStudioAsync(studioTarget, TimeSpan.FromMilliseconds(500));
            var engineTarget = new RecordingSyncTarget();
            var engine = await _peers.StartEngineAsync("Engine1", engineTarget);
            await WaitUntilAsync(() => engine.LastAppliedId == studio.LastAppliedId, 15000,
                () => $"studio={studio.LastAppliedId} engine={engine.LastAppliedId}");

            return (studio, studioTarget, engine, engineTarget);
        }

        private static List<Guid> Send(SyncPeer peer, int firstIndex, int count)
        {
            var ids = new List<Guid>();
            for (var i = 0; i < count; i++)
            {
                var id = OrderedGuid(firstIndex + i);
                ids.Add(id);
                peer.SendMessage(new MessageOnClick(id));
            }

            return ids;
        }

        // A leftover server from a killed test run still answers here. The test skips instead of
        // starting a second server that fails to bind and runs against the stale one.
        private static bool PortIsBusy(int port)
        {
            try
            {
                using var client = new TcpClient();
                var connect = client.BeginConnect("127.0.0.1", port, null, null);
                if (!connect.AsyncWaitHandle.WaitOne(1000))
                    return false;

                client.EndConnect(connect);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        [SkippableFact]
        public async Task Peers_SurviveAnOutage_AndCatchUp()
        {
            Skip.IfNot(File.Exists(MemuraiPath), SkipReason);
            Skip.If(PortIsBusy(Port), $"Port {Port} is busy. Stop the process that uses it.");

            using var directory = TempFolder.Create("redisoutage");
            var server = new PrivateMemurai(MemuraiPath, Port, "--save", "", "--appendonly", "yes", "--dir", directory.Path);
            try
            {
                server.Start();

                var (a, studioTarget, b, engineTarget) = await StartPairAsync();
                var writer2 = await _peers.StartWriterAsync("Writer2", new RecordingSyncTarget());

                var fromA = Send(a, 0, 5);
                await WaitUntilAsync(() => Clicks(engineTarget).Count == 5, 15000, () => $"applied={Clicks(engineTarget).Count}");

                var watch = Stopwatch.StartNew();
                server.Kill();
                await WaitUntilAsync(() => !a.IsConnected && !b.IsConnected, 30000, () => $"studio={a.Status} engine={b.Status}");
                var detected = watch.ElapsedMilliseconds;

                Assert.Equal("Reconnecting", a.Status);

                fromA.AddRange(Send(a, 5, 5));
                // The engine does not write. Writer2 stands in for the engine-to-Studio direction.
                var fromB = Send(writer2, 100, 3);

                Assert.True(a.PendingMessages >= 5, $"The studio holds {a.PendingMessages} messages.");
                Assert.True(writer2.PendingMessages >= 3, $"Writer2 holds {writer2.PendingMessages} messages.");

                await Task.Delay(5000);
                Assert.True(a.IsJoined, "The studio left the sync during the outage.");
                Assert.True(b.IsJoined, "The engine left the sync during the outage.");

                watch.Restart();
                server.Start();
                await WaitUntilAsync(() => a.IsConnected && b.IsConnected, 60000, () => $"studio={a.Status} engine={b.Status}");
                var reconnected = watch.ElapsedMilliseconds;

                watch.Restart();
                await WaitUntilAsync(() => a.PendingMessages == 0 && writer2.PendingMessages == 0, 30000,
                    () => $"studio={a.PendingMessages} writer2={writer2.PendingMessages}");
                // The engine applies every foreign sender, so it sees Writer2's 3 clicks too.
                await WaitUntilAsync(() => Clicks(engineTarget).Count == 13 && Clicks(studioTarget).Count == 3, 30000,
                    () => $"engine={Clicks(engineTarget).Count} studio={Clicks(studioTarget).Count}");
                await WaitUntilAsync(() => a.LastAppliedId == b.LastAppliedId && a.IsInSync && b.IsInSync, 30000,
                    () => $"studio={a.LastAppliedId}/{a.IsInSync} engine={b.LastAppliedId}/{b.IsInSync}");
                var caughtUp = watch.ElapsedMilliseconds;

                // The engine's applied clicks interleave fromA and fromB. Each sender's own
                // clicks stay in order.
                var engineClicks = Clicks(engineTarget);
                Assert.Equal(fromA, engineClicks.Where(id => fromA.Contains(id)).ToList());
                Assert.Equal(fromB, engineClicks.Where(id => fromB.Contains(id)).ToList());
                Assert.Equal(fromB, Clicks(studioTarget));

                var lateTarget = new RecordingSyncTarget();
                var c = await _peers.StartEngineAsync("Engine2", lateTarget);
                await WaitUntilAsync(() => c.LastAppliedId == a.LastAppliedId, 15000,
                    () => $"studio={a.LastAppliedId} late={c.LastAppliedId}");

                Assert.Equal(ProjectStateHash.Compute(studioTarget.Model), ProjectStateHash.Compute(lateTarget.Model));

                _output.WriteLine($"Outage seen after {detected} ms. Reconnected after {reconnected} ms. Caught up after {caughtUp} ms.");
            }
            finally
            {
                await _peers.StopPeersAsync();
                server.Dispose();
            }
        }

        [SkippableFact]
        public async Task Peers_SurviveAnOutage_ThatLosesTheData()
        {
            Skip.IfNot(File.Exists(MemuraiPath), SkipReason);
            Skip.If(PortIsBusy(Port), $"Port {Port} is busy. Stop the process that uses it.");

            var server = new PrivateMemurai(MemuraiPath, Port, "--save", "", "--appendonly", "no");
            try
            {
                server.Start();

                var (a, studioTarget, b, engineTarget) = await StartPairAsync();
                var writer2 = await _peers.StartWriterAsync("Writer2", new RecordingSyncTarget());

                Send(a, 0, 5);
                await WaitUntilAsync(() => Clicks(engineTarget).Count == 5, 15000, () => $"applied={Clicks(engineTarget).Count}");

                var beforeOutage = a.LastAppliedId;

                var watch = Stopwatch.StartNew();
                server.Kill();
                await WaitUntilAsync(() => !a.IsConnected && !b.IsConnected, 30000, () => $"studio={a.Status} engine={b.Status}");
                var detected = watch.ElapsedMilliseconds;

                Send(a, 5, 5);
                // The engine does not write. Writer2 stands in for the engine-to-Studio direction.
                Send(writer2, 100, 3);
                await Task.Delay(5000);

                watch.Restart();
                server.Start();
                await WaitUntilAsync(() => a.IsConnected && b.IsConnected, 60000, () => $"studio={a.Status} engine={b.Status}");
                var reconnected = watch.ElapsedMilliseconds;

                await Task.Delay(15000);

                await using var store = await _peers.ObserverStoreAsync();
                var snapshot = await store.ReadSnapshotAsync();
                var tail = await store.ReadTailAsync();
                var entries = await store.ReadRangeAsync(StreamPosition.Zero, 1000);

                _output.WriteLine($"Outage seen after {detected} ms. Reconnected after {reconnected} ms.");
                _output.WriteLine($"Position before the outage: {beforeOutage}.");
                _output.WriteLine($"Studio: status={a.Status} joined={a.IsJoined} pending={a.PendingMessages} " +
                    $"lastApplied={a.LastAppliedId} tail={a.TailId} sent={a.SentMessages} applied={a.AppliedMessages} error='{a.ErrorMessage}'");
                _output.WriteLine($"Engine: status={b.Status} joined={b.IsJoined} pending={b.PendingMessages} " +
                    $"lastApplied={b.LastAppliedId} tail={b.TailId} sent={b.SentMessages} applied={b.AppliedMessages} error='{b.ErrorMessage}'");
                _output.WriteLine($"Store: snapshot={(snapshot == null ? "none" : snapshot.StreamId.ToString())} tail={tail} entries={entries.Count}");
                _output.WriteLine($"Studio applied {Clicks(studioTarget).Count} clicks. Engine applied {Clicks(engineTarget).Count} clicks.");

                Assert.True(a.IsConnected, "The studio did not reconnect.");
                Assert.True(b.IsConnected, "The engine did not reconnect.");

                // The studio writes the snapshot again, so a late engine still finds the state.
                await WaitUntilAsync(() => store.ReadSnapshotIdAsync().GetAwaiter().GetResult() != StreamPosition.Zero,
                    10000, () => "The store has no snapshot.");

                var lateTarget = new RecordingSyncTarget();
                var c = await _peers.StartEngineAsync("Engine2", lateTarget);
                await WaitUntilAsync(() => c.LastAppliedId == a.LastAppliedId, 15000,
                    () => $"studio={a.LastAppliedId} late={c.LastAppliedId}");

                Assert.Equal(ProjectStateHash.Compute(studioTarget.Model), ProjectStateHash.Compute(lateTarget.Model));
            }
            finally
            {
                await _peers.StopPeersAsync();
                server.Dispose();
            }
        }

        // The server comes back with the data of an earlier save.
        [SkippableFact]
        public async Task Studio_AfterARestartOnAnOlderDump_KeepsItsProjectAndIsNotInSync()
        {
            Skip.IfNot(File.Exists(MemuraiPath), SkipReason);
            Skip.If(PortIsBusy(Port), $"Port {Port} is busy. Stop the process that uses it.");

            using var directory = TempFolder.Create("redisolder");
            var server = new PrivateMemurai(MemuraiPath, Port, "--save", "", "--appendonly", "no", "--dir", directory.Path);
            try
            {
                server.Start();

                var target = new RecordingSyncTarget { Model = ModelWithOneComposition() };
                var studio = await _peers.StartStudioAsync(target);
                var saved = studio.LastAppliedId;
                server.Save();

                Send(studio, 0, 5);
                await WaitUntilAsync(() => studio.PendingMessages == 0 && studio.IsInSync && studio.LastAppliedId > saved, 15000,
                    () => $"studio={studio.LastAppliedId} pending={studio.PendingMessages}");
                var model = target.Model;

                server.Kill();
                await WaitUntilAsync(() => !studio.IsConnected, 30000, () => $"studio={studio.Status}");
                // An edit during the outage must not hide the older data.
                Send(studio, 5, 1);
                server.Start();
                await WaitUntilAsync(() => studio.Phase == SyncPhase.NotInSync, 60000,
                    () => $"studio={studio.Status} snapshots={target.SnapshotsApplied} error={studio.ErrorMessage}");

                await using var store = await _peers.ObserverStoreAsync();
                Assert.Equal(saved, await store.ReadTailAsync());
                Assert.False(studio.IsJoined);
                Assert.Same(model, target.Model);
                Assert.Equal(0, target.SnapshotsApplied);
            }
            finally
            {
                await _peers.StopPeersAsync();
                server.Dispose();
            }
        }

        [SkippableFact]
        public Task Push_AfterARestartOnAnOlderDump_ReachesTheEngine() => RestartWithAnEngineOnAnOlderDumpAsync(studio => studio.PushAsync());

        [SkippableFact]
        public Task Pull_AfterARestartOnAnOlderDump_ReachesTheEngine() => RestartWithAnEngineOnAnOlderDumpAsync(studio => studio.JoinAsync());

        // The engine keeps its project until the user pushes or pulls.
        private async Task RestartWithAnEngineOnAnOlderDumpAsync(Func<SyncPeer, Task> choose)
        {
            Skip.IfNot(File.Exists(MemuraiPath), SkipReason);
            Skip.If(PortIsBusy(Port), $"Port {Port} is busy. Stop the process that uses it.");

            using var directory = TempFolder.Create("redisolder");
            var server = new PrivateMemurai(MemuraiPath, Port, "--save", "", "--appendonly", "no", "--dir", directory.Path);
            try
            {
                server.Start();
                var (studio, studioTarget, engine, engineTarget) = await StartPairAsync();
                var saved = ProjectStateHash.Compute(studioTarget.Model);
                server.Save();

                studioTarget.Model = ModelWithOneComposition();
                var show = ProjectStateHash.Compute(studioTarget.Model);
                Assert.NotEqual(saved, show);
                await studio.PushAsync();
                await WaitUntilAsync(() => ProjectStateHash.Compute(engineTarget.Model) == show, 15000, () => $"engine={engine.Status}");

                server.Kill();
                await WaitUntilAsync(() => !studio.IsConnected && !engine.IsConnected, 30000, () => $"studio={studio.Status} engine={engine.Status}");
                server.Start();
                await WaitUntilAsync(() => studio.Phase == SyncPhase.NotInSync && engine.Phase == SyncPhase.NotInSync, 60000,
                    () => $"studio={studio.Status} engine={engine.Status}");
                Assert.Equal(show, ProjectStateHash.Compute(engineTarget.Model));

                await choose(studio);

                await WaitUntilAsync(() => engine.IsInSync && engine.LastAppliedId == studio.LastAppliedId, 15000,
                    () => $"studio={studio.Status} {studio.LastAppliedId} engine={engine.Status} {engine.LastAppliedId}");
                Assert.Equal(ProjectStateHash.Compute(studioTarget.Model), ProjectStateHash.Compute(engineTarget.Model));
            }
            finally
            {
                await _peers.StopPeersAsync();
                server.Dispose();
            }
        }

        // A peer that starts before its server must join soon after the server comes up.
        [SkippableFact]
        public async Task Start_BeforeTheServerIsUp_JoinsSoonAfterItComesUp()
        {
            Skip.IfNot(File.Exists(MemuraiPath), SkipReason);
            Skip.If(PortIsBusy(Port), $"Port {Port} is busy. Stop the process that uses it.");

            var server = new PrivateMemurai(MemuraiPath, Port, "--save", "", "--appendonly", "no");
            try
            {
                var target = new RecordingSyncTarget();
                var peer = _peers.NewPeer(target, isWriter: false);
                peer.StartAndJoin(_peers.Options("Engine1", "engine"));

                await Task.Delay(3000);
                Assert.Equal("Connecting", peer.Status);

                server.Start();
                var watch = Stopwatch.StartNew();
                await WaitUntilAsync(() => peer.IsJoined, 15000, () => $"status={peer.Status} error={peer.ErrorMessage}");
                var joined = watch.ElapsedMilliseconds;

                var source = joined < 1500 ? "the client raised the restored event" : "the poll found the server";
                _output.WriteLine($"Joined {joined} ms after the server answered: {source}.");
                Assert.True(joined < 5000, $"The join took {joined} ms.");
            }
            finally
            {
                await _peers.StopPeersAsync();
                server.Dispose();
            }
        }
    }
}
