using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Threading.Tasks;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests
{
    // Records the applied messages and snapshots instead of a Project, so a test needs no full graph.
    public class RecordingSyncTarget : ISyncTarget
    {
        private readonly object _gate = new();
        private readonly List<IMessage> _applied = new();

        public ProjectModel Model { get; set; } = new();
        public int SnapshotsApplied { get; private set; }

        public IReadOnlyList<IMessage> Applied
        {
            get
            {
                lock (_gate)
                    return _applied.ToArray();
            }
        }

        public ProjectModel Capture() => Model;

        public void ApplySnapshot(ProjectModel model)
        {
            lock (_gate)
            {
                Model = model;
                SnapshotsApplied++;
            }
        }

        public void Apply(IMessage message)
        {
            lock (_gate)
            {
                if (message is MessageProjectSnapshot snapshot)
                {
                    Model = snapshot.Model;
                    SnapshotsApplied++;
                }
                _applied.Add(message);
            }
        }
    }

    // A store whose ConnectAsync never completes, for tests of the non-blocking start.
    public class HangingSyncStore : ISyncStore
    {
        public bool IsConnected => false;
        public string LastError => string.Empty;
        public event Action<ISyncStore, bool> ConnectionChanged { add { } remove { } }

        public Task ConnectAsync(CancellationToken ct) => Task.Delay(Timeout.Infinite, ct);
        public Task<Snapshot> ReadSnapshotAsync() => throw new InvalidOperationException();
        public Task<StreamPosition> ReadSnapshotIdAsync() => throw new InvalidOperationException();
        public Task WriteSnapshotAsync(Snapshot snapshot) => throw new InvalidOperationException();
        public Task<StreamPosition> AppendAsync(byte[] envelope) => throw new InvalidOperationException();
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => throw new InvalidOperationException();
        public Task<StreamEntry> ReadOldestAsync() => throw new InvalidOperationException();
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => throw new InvalidOperationException();
        public Task<StreamPosition> ReadTailAsync() => throw new InvalidOperationException();
        public Task TrimAsync(StreamPosition minId) => throw new InvalidOperationException();
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => throw new InvalidOperationException();
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => throw new InvalidOperationException();
        public ValueTask DisposeAsync() => default;
    }

    // Wraps a store. Records the thread of every data call, and can fail every data call on demand.
    public class WrappingSyncStore : ISyncStore
    {
        private readonly Action<ISyncStore, bool> _forward;

        private ISyncStore _inner;

        public WrappingSyncStore(ISyncStore inner)
        {
            // The wrapper is the store the peer knows, so it sends itself as the sender.
            _forward = (_, value) => ConnectionChanged?.Invoke(this, value);
            _inner = inner;
            _inner.ConnectionChanged += _forward;
        }

        // Puts another store behind the wrapper, like a replacement host under the same address.
        public void Replace(ISyncStore inner)
        {
            _inner.ConnectionChanged -= _forward;
            _inner = inner;
            _inner.ConnectionChanged += _forward;
        }

        private int _writeSnapshotCalls;
        private int _failedCalls;
        private int _oldestReadCalls;

        public ConcurrentBag<int> CallThreads { get; } = new();
        public bool Fail { get; set; }
        public int FailedCalls => Volatile.Read(ref _failedCalls);

        public int WriteSnapshotCalls => Volatile.Read(ref _writeSnapshotCalls);

        // The reads of the oldest entry, the call that a heartbeat tick makes only for a gap check.
        public int OldestReadCalls => Volatile.Read(ref _oldestReadCalls);

        public ConcurrentQueue<StreamPosition> TrimCalls { get; } = new();

        // Lets a test hold a snapshot read open, to check what happens during a join.
        public Func<Task> BeforeReadSnapshot { get; set; }

        // Lets a test hold a snapshot write open, to check what happens during a compaction.
        public Func<Task> BeforeWriteSnapshot { get; set; }

        // Lets a test hold an append open, to check what happens while an own entry is pending.
        public Func<Task> BeforeAppend { get; set; }

        // Lets a test hold a tail read open, to check what happens during a presence tick.
        public Func<Task> BeforeReadTail { get; set; }

        // Lets a test hold a blocking read open, to check what happens after a long pause.
        public Func<Task> BeforeReadBlocking { get; set; }

        // Lets a test hold entries that a blocking read found, to check what happens when the peer
        // restarts before it applies them.
        public Func<Task> AfterReadBlocking { get; set; }

        public bool IsConnected => !Fail && _inner.IsConnected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public void SetFail(bool fail)
        {
            Fail = fail;
            ConnectionChanged?.Invoke(this, !fail);
        }

        private readonly ConcurrentDictionary<string, int> _failedByCall = new();

        // Which calls failed, for example "ReadBlockingAsync=2,HeartbeatAsync=5". A test prints it when a wait times out.
        public string FailedSummary => string.Join(",", _failedByCall.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"));

        // The reads of the follower that failed. The follower is in its recovery after one of its own reads failed.
        // A read that was already running when the outage began is not failed, and it can still deliver entries.
        // A test that writes entries during an outage waits for this count first, so the follower cannot read them.
        public int FailedReads => _failedByCall.TryGetValue(nameof(ISyncStore.ReadBlockingAsync), out var count) ? count : 0;

        private void Enter([CallerMemberName] string call = "")
        {
            CallThreads.Add(Environment.CurrentManagedThreadId);
            if (!Fail) return;

            Interlocked.Increment(ref _failedCalls);
            _failedByCall.AddOrUpdate(call, 1, (_, count) => count + 1);
            throw new InvalidOperationException("The store is failing.");
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public async Task<Snapshot> ReadSnapshotAsync()
        {
            Enter();
            var gate = BeforeReadSnapshot;
            if (gate != null)
                await gate();

            return await _inner.ReadSnapshotAsync();
        }
        public Task<StreamPosition> ReadSnapshotIdAsync() { Enter(); return _inner.ReadSnapshotIdAsync(); }
        public async Task WriteSnapshotAsync(Snapshot snapshot)
        {
            Enter();
            Interlocked.Increment(ref _writeSnapshotCalls);
            var gate = BeforeWriteSnapshot;
            if (gate != null)
                await gate();

            await _inner.WriteSnapshotAsync(snapshot);
        }
        public async Task<StreamPosition> AppendAsync(byte[] envelope)
        {
            Enter();
            var gate = BeforeAppend;
            if (gate != null)
                await gate();

            return await _inner.AppendAsync(envelope);
        }
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count)
        {
            Enter();
            return _inner.ReadRangeAsync(afterExclusive, count);
        }
        public Task<StreamEntry> ReadOldestAsync()
        {
            Enter();
            Interlocked.Increment(ref _oldestReadCalls);
            return _inner.ReadOldestAsync();
        }
        public async Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct)
        {
            Enter();
            var before = BeforeReadBlocking;
            if (before != null)
                await before();

            var entries = await _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
            var gate = AfterReadBlocking;
            if (entries.Count > 0 && gate != null)
                await gate();

            return entries;
        }
        public async Task<StreamPosition> ReadTailAsync()
        {
            Enter();
            var gate = BeforeReadTail;
            if (gate != null)
                await gate();

            var tail = await _inner.ReadTailAsync();
            var after = AfterReadTail;
            if (after != null)
                await after();

            return tail;
        }

        // Lets a test hold a tail that was read, to check what happens when the tail is old at the tick.
        public Func<Task> AfterReadTail { get; set; }
        public Task TrimAsync(StreamPosition minId) { Enter(); TrimCalls.Enqueue(minId); return _inner.TrimAsync(minId); }
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) { Enter(); return _inner.HeartbeatAsync(peerId, fields, ttl); }
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() { Enter(); return _inner.ListPeersAsync(); }
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }

    // Raises ConnectionChanged(true) many times after the connect, like the ConnectionRestored
    // events of the Redis client.
    public sealed class ReconnectingSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;

        public ReconnectingSyncStore(ISyncStore inner)
        {
            _inner = inner;
            _inner.ConnectionChanged += (_, value) => ConnectionChanged?.Invoke(this, value);
        }

        public bool IsConnected => _inner.IsConnected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public async Task ConnectAsync(CancellationToken ct)
        {
            await _inner.ConnectAsync(ct);
            _ = Task.Run(async () =>
            {
                for (var i = 0; i < 100; i++)
                {
                    ConnectionChanged?.Invoke(this, true);
                    await Task.Delay(1);
                }
            });
        }

        public Task<Snapshot> ReadSnapshotAsync() => _inner.ReadSnapshotAsync();
        public Task<StreamPosition> ReadSnapshotIdAsync() => _inner.ReadSnapshotIdAsync();
        public Task WriteSnapshotAsync(Snapshot snapshot) => _inner.WriteSnapshotAsync(snapshot);
        public Task<StreamPosition> AppendAsync(byte[] envelope) => _inner.AppendAsync(envelope);
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => _inner.ReadRangeAsync(afterExclusive, count);
        public Task<StreamEntry> ReadOldestAsync() => _inner.ReadOldestAsync();
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
        public Task<StreamPosition> ReadTailAsync() => _inner.ReadTailAsync();
        public Task TrimAsync(StreamPosition minId) => _inner.TrimAsync(minId);
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.HeartbeatAsync(peerId, fields, ttl);
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }

    // Runs dispatched actions on one dedicated thread, like a UI thread.
    public sealed class SingleThreadDispatcher : IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;

        public SingleThreadDispatcher()
        {
            _thread = new Thread(Run) { IsBackground = true };
            _thread.Start();
        }

        public int ThreadId => _thread.ManagedThreadId;

        public void Post(Action action) => _queue.Add(action);

        private void Run()
        {
            foreach (var action in _queue.GetConsumingEnumerable())
                action();
        }

        public void Dispose() => _queue.CompleteAdding();
    }

    // A store that keeps its handlers after a remove, like the store of a run that subscribed
    // after its own Stop. Only the sender tells such a store from the current one.
    public sealed class LingeringSyncStore : ISyncStore
    {
        private readonly InMemorySyncStore _inner;
        private Action<ISyncStore, bool> _handlers;

        public LingeringSyncStore(InMemorySyncStore inner) => _inner = inner;

        public bool IsConnected => _inner.IsConnected;
        public string LastError { get; private set; } = string.Empty;

        public event Action<ISyncStore, bool> ConnectionChanged
        {
            add => _handlers += value;
            remove { }
        }

        public void SimulateDisconnect(string reason)
        {
            LastError = reason;
            _handlers?.Invoke(this, false);
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public Task<Snapshot> ReadSnapshotAsync() => _inner.ReadSnapshotAsync();
        public Task<StreamPosition> ReadSnapshotIdAsync() => _inner.ReadSnapshotIdAsync();
        public Task WriteSnapshotAsync(Snapshot snapshot) => _inner.WriteSnapshotAsync(snapshot);
        public Task<StreamPosition> AppendAsync(byte[] envelope) => _inner.AppendAsync(envelope);
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) => _inner.ReadRangeAsync(afterExclusive, count);
        public Task<StreamEntry> ReadOldestAsync() => _inner.ReadOldestAsync();
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) => _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct);
        public Task<StreamPosition> ReadTailAsync() => _inner.ReadTailAsync();
        public Task TrimAsync(StreamPosition minId) => _inner.TrimAsync(minId);
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) => _inner.HeartbeatAsync(peerId, fields, ttl);
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() => _inner.ListPeersAsync();
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }

    // A store that fails its data calls while it still reports the connection, like a Redis
    // client whose commands time out. A test can also take the connection away.
    public sealed class UnreliableSyncStore : ISyncStore
    {
        private readonly ISyncStore _inner;
        private int _failedCalls;
        private volatile bool _connected = true;
        private volatile bool _fail;

        public UnreliableSyncStore(ISyncStore inner) => _inner = inner;

        public bool Fail { get => _fail; set => _fail = value; }
        public int FailedCalls => Volatile.Read(ref _failedCalls);

        public bool IsConnected => _connected;
        public string LastError => _inner.LastError;
        public event Action<ISyncStore, bool> ConnectionChanged;

        public void SetConnected(bool connected)
        {
            _connected = connected;
            ConnectionChanged?.Invoke(this, connected);
        }

        private void Enter()
        {
            if (!_fail && _connected) return;

            Interlocked.Increment(ref _failedCalls);
            throw new InvalidOperationException("The store is failing.");
        }

        public Task ConnectAsync(CancellationToken ct) => _inner.ConnectAsync(ct);
        public Task<Snapshot> ReadSnapshotAsync() { Enter(); return _inner.ReadSnapshotAsync(); }
        public Task<StreamPosition> ReadSnapshotIdAsync() { Enter(); return _inner.ReadSnapshotIdAsync(); }
        public Task WriteSnapshotAsync(Snapshot snapshot) { Enter(); return _inner.WriteSnapshotAsync(snapshot); }
        public Task<StreamPosition> AppendAsync(byte[] envelope) { Enter(); return _inner.AppendAsync(envelope); }
        public Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count) { Enter(); return _inner.ReadRangeAsync(afterExclusive, count); }
        public Task<StreamEntry> ReadOldestAsync() { Enter(); return _inner.ReadOldestAsync(); }
        public Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct) { Enter(); return _inner.ReadBlockingAsync(afterExclusive, count, timeout, ct); }
        public Task<StreamPosition> ReadTailAsync() { Enter(); return _inner.ReadTailAsync(); }
        public Task TrimAsync(StreamPosition minId) { Enter(); return _inner.TrimAsync(minId); }
        public Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl) { Enter(); return _inner.HeartbeatAsync(peerId, fields, ttl); }
        public Task<IReadOnlyList<PeerInfo>> ListPeersAsync() { Enter(); return _inner.ListPeersAsync(); }
        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }

    // Starts whole peers over Redis under one key prefix and stops them again.
    public sealed class RedisPeerHarness
    {
        private readonly List<SyncPeer> _peers = new();
        private readonly SyncOptions _defaults;
        private readonly int _joinTimeoutMs;

        public RedisPeerHarness(string prefix, SyncOptions defaults, int joinTimeoutMs)
        {
            Prefix = prefix;
            _defaults = defaults;
            _joinTimeoutMs = joinTimeoutMs;
        }

        public string Prefix { get; }

        public SyncOptions Options(string name, string role) =>
            _defaults with { KeyPrefix = Prefix, PeerName = name, Role = role };

        public SyncPeer NewPeer(ISyncTarget target, bool isWriter = true)
        {
            var peer = new SyncPeer(target, new ControlMessenger(), o => new RedisSyncStore(o)) { IsWriter = isWriter };
            _peers.Add(peer);
            return peer;
        }

        public SyncPeer NewStudio(ISyncTarget target, TimeSpan? compactionDelay = null)
        {
            var peer = NewPeer(target);
            peer.ListPeersEnabled = true;
            peer.CompactionEnabled = true;
            if (compactionDelay != null)
                peer.CompactionDelay = compactionDelay.Value;

            return peer;
        }

        public async Task<SyncPeer> StartStudioAsync(ISyncTarget target, TimeSpan? compactionDelay = null)
        {
            var peer = NewStudio(target, compactionDelay);
            peer.Start(Options("Studio", "studio"));
            await WaitForJoinAsync(peer);
            return peer;
        }

        public async Task<SyncPeer> StartEngineAsync(string name, ISyncTarget target)
        {
            var peer = NewPeer(target, isWriter: false);
            peer.StartAndJoin(Options(name, "engine"));
            await WaitForJoinAsync(peer);
            return peer;
        }

        // A second writer, for the engine-to-Studio direction. Only the wiring keeps engines from sending.
        public async Task<SyncPeer> StartWriterAsync(string name, ISyncTarget target)
        {
            var peer = NewPeer(target);
            peer.StartAndJoin(Options(name, "studio"));
            await WaitForJoinAsync(peer);
            return peer;
        }

        public async Task<RedisSyncStore> ObserverStoreAsync()
        {
            var store = new RedisSyncStore(Options("observer", "test"));
            await store.ConnectAsync(CancellationToken.None);
            Assert.True(store.IsConnected);
            return store;
        }

        // Waits for the loops of every peer, so no call reaches the server after the test.
        public async Task StopPeersAsync()
        {
            foreach (var peer in _peers)
                peer.Dispose();

            foreach (var peer in _peers)
                await Task.WhenAny(peer.Stopped, Task.Delay(TimeSpan.FromSeconds(10)));

            _peers.Clear();
        }

        private Task WaitForJoinAsync(SyncPeer peer) =>
            SyncTestHelpers.WaitUntilAsync(() => peer.IsJoined, _joinTimeoutMs, () => $"status={peer.Status} error={peer.ErrorMessage}");
    }

    // Holds a store call of WrappingSyncStore until the test releases it.
    public sealed class StoreGate
    {
        private readonly TaskCompletionSource<bool> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _passed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool IsReached => _reached.Task.IsCompleted;

        public async Task Hold()
        {
            _reached.TrySetResult(true);
            await _release.Task;
            _passed.TrySetResult(true);
        }

        public void Release() => _release.SetResult(true);

        // Releases the held call, waits until the call goes on, and gives the peer one settle tick to act on its result.
        public async Task ReleaseAndSettleAsync()
        {
            Release();
            await _passed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await SyncTestHelpers.SettleAsync();
        }
    }

    public static class SyncTestHelpers
    {
        // The unit tests drive an in-memory store, so they do not need the real waits. Retention and
        // CompactionDelay keep their defaults: the compaction tests set their own delay, and the
        // retention tests count on the sixty seconds. StalePause too, because one test sets its own.
        public static readonly SyncTimings Fast = SyncTimings.Default with
        {
            ReadTimeout = TimeSpan.FromMilliseconds(50),
            HeartbeatInterval = TimeSpan.FromMilliseconds(100),
            HeartbeatTtl = TimeSpan.FromMilliseconds(300),
            RetryDelay = TimeSpan.FromMilliseconds(50),
            MinBackoff = TimeSpan.FromMilliseconds(50),
            MaxBackoff = TimeSpan.FromMilliseconds(200),
            StopTimeout = TimeSpan.FromMilliseconds(500)
        };

        // One heartbeat and one blocking read of Fast. A peer that reacts to an earlier event has done it after this tick.
        public static Task SettleAsync() => Task.Delay(Fast.HeartbeatInterval + Fast.ReadTimeout);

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

        // A snapshot of the model at the stream position, as another peer writes it.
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

        public static Snapshot SnapshotOf(ProjectModel model, StreamPosition id) =>
            new Snapshot(MessagePackSerialization.Serialize(model), id, "other", DateTime.UtcNow, SyncProtocol.Version);

        public static ProjectModel ModelOf(Snapshot snapshot) =>
            MessagePackSerialization.Deserialize<ProjectModel>(new ReadOnlyMemory<byte>(snapshot.Model));

        // Writes a project with one composition as the snapshot that an engine joins.
        public static async Task WriteProjectSnapshotAsync(InMemorySyncStore store)
        {
            await store.ConnectAsync(default);
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), StreamPosition.Zero));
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

        public static byte[] Envelope(string sender, IMessage message) =>
            MessagePackSerialization.Serialize(new MessageEnvelope
            {
                SenderID = sender,
                MessageID = Guid.NewGuid(),
                Payload = message
            });

        public static SyncPeer CreatePeer(ISyncTarget target, ISyncStore store, ControlMessenger messenger = null, bool isWriter = true)
            => new SyncPeer(target, messenger ?? new ControlMessenger(), _ => store) { IsWriter = isWriter, Timings = Fast };

        public static SyncOptions Options(string name) => SyncOptions.Defaults with { PeerName = name, Role = "test" };
    }
}
