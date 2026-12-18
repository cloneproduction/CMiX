// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using StackExchange.Redis;
using CMiX.Core.Networking.Workers;
using RedisStreamEntry = StackExchange.Redis.StreamEntry;

namespace CMiX.Core.Networking.Store
{
    // The Redis implementation of the store. Keys live under one configurable prefix, so several
    // projects can share one server.
    public sealed class RedisSyncStore : ISyncStore
    {
        private const string EnvelopeField = "env";

        private readonly SyncOptions _options;
        private readonly string _snapshotKey;
        private readonly string _streamKey;
        private readonly string _tailKey;
        private readonly string _peerKeyPrefix;
        private readonly RedisChannel _wakeChannel;
        private readonly WakeSignal _wake = new();
        private readonly RedisConnection _connection;

        public RedisSyncStore(SyncOptions options)
        {
            _options = options.WithFallbacks();
            _snapshotKey = _options.KeyPrefix + ":snapshot";
            _streamKey = _options.KeyPrefix + ":updates";
            _tailKey = _options.KeyPrefix + ":tail";
            _peerKeyPrefix = _options.KeyPrefix + ":peers:";
            _wakeChannel = RedisChannel.Literal(_options.KeyPrefix + ":wake");
            _connection = new RedisConnection(_options, _wakeChannel, _wake.Set, () => ConnectionChanged?.Invoke(this, IsConnected));
        }

        public bool IsConnected => _connection.IsConnected;

        public string LastError => _connection.LastError;

        public event Action<ISyncStore, bool> ConnectionChanged;

        public Task ConnectAsync(CancellationToken ct) => _connection.ConnectAsync(ct);

        private IDatabase Database() => _connection.Database();

        public async Task<Snapshot> ReadSnapshotAsync()
        {
            var entries = await Database().HashGetAllAsync(_snapshotKey).ConfigureAwait(false);
            return SnapshotFields.Read(entries);
        }

        public async Task<StreamPosition> ReadSnapshotIdAsync()
        {
            var value = await Database().HashGetAsync(_snapshotKey, SnapshotFields.StreamId).ConfigureAwait(false);
            return StreamPosition.TryParse(value, out var id) ? id : StreamPosition.Zero;
        }

        public async Task<int?> ReadSnapshotProtocolAsync()
        {
            var fields = new RedisValue[] { SnapshotFields.StreamId, SyncProtocol.Field };
            var values = await Database().HashGetAsync(_snapshotKey, fields).ConfigureAwait(false);
            if (values[0].IsNull)
                return null;

            return SyncProtocol.Parse(values[1]);
        }

        public Task WriteSnapshotAsync(Snapshot snapshot)
        {
            var keys = new RedisKey[] { _snapshotKey, _tailKey };
            var values = new List<RedisValue> { snapshot.StreamId.ToString() };
            foreach (var entry in SnapshotFields.Write(snapshot))
            {
                values.Add(entry.Name);
                values.Add(entry.Value);
            }

            return RunAsync(RedisScripts.WriteSnapshot, keys, values.ToArray());
        }

        public Task<StreamPosition> AppendAsync(byte[] envelope) => AppendAfterAsync(envelope, StreamPosition.Zero);

        public async Task<StreamPosition> AppendAfterAsync(byte[] envelope, StreamPosition position)
        {
            // The tail key spares every reader an XINFO of the stream.
            var keys = new RedisKey[] { _streamKey, _tailKey };
            var values = new RedisValue[] { position.ToString(), envelope, _wakeChannel.ToString() };
            var id = await RunAsync(RedisScripts.Append, keys, values).ConfigureAwait(false);
            return StreamPosition.Parse((string)id);
        }

        private async Task<RedisResult> RunAsync(string script, RedisKey[] keys, RedisValue[] values)
        {
            var result = await Database().ScriptEvaluateAsync(script, keys, values).ConfigureAwait(false);
            if (result.IsNull)
                throw new StoreBehindException();

            return result;
        }

        public async Task<IReadOnlyList<StreamEntry>> ReadRangeAsync(StreamPosition afterExclusive, int count)
        {
            // The "(" prefix asks Redis for an exclusive start. Redis 6.2 and later support it.
            var minId = "(" + afterExclusive;
            var entries = await Database().StreamRangeAsync(_streamKey, minId, "+", count).ConfigureAwait(false);
            return Convert(entries);
        }

        public async Task<StreamEntry> ReadOldestAsync()
        {
            var entries = await ReadRangeAsync(StreamPosition.Zero, 1).ConfigureAwait(false);
            if (entries.Count == 0)
                return null;

            return entries[0];
        }

        public async Task<IReadOnlyList<StreamEntry>> ReadBlockingAsync(StreamPosition afterExclusive, int count, TimeSpan timeout, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var entries = await ReadRangeAsync(afterExclusive, count).ConfigureAwait(false);
            if (entries.Count > 0)
                return entries;

            // XREAD BLOCK is not used. StackExchange.Redis multiplexes one connection, so a blocking
            // command would stall every other caller. A pub/sub wake-up does the same job.
            var signaled = await _wake.WaitAsync(timeout, ct).ConfigureAwait(false);
            if (!signaled)
                return Array.Empty<StreamEntry>();

            return await ReadRangeAsync(afterExclusive, count).ConfigureAwait(false);
        }

        // XINFO STREAM returns the first and the last entry with their payloads, so the tail key is
        // read instead. A store written before the key existed falls back to the newest entry.
        public async Task<StreamPosition> ReadTailAsync()
        {
            var database = Database();
            var value = await database.StringGetAsync(_tailKey).ConfigureAwait(false);
            if (StreamPosition.TryParse(value, out var tail))
                return tail;

            var entries = await database.StreamRangeAsync(_streamKey, "-", "+", 1, Order.Descending).ConfigureAwait(false);
            if (entries is null || entries.Length == 0)
                return StreamPosition.Zero;

            if (!StreamPosition.TryParse(entries[0].Id, out var id))
                return StreamPosition.Zero;

            // Fills the key so the next reader skips this fallback. A key that an append wrote in the meantime stays.
            await database.StringSetAsync(_tailKey, entries[0].Id, when: When.NotExists).ConfigureAwait(false);
            return id;
        }

        public Task TrimAsync(StreamPosition minId, StreamPosition position)
        {
            var keys = new RedisKey[] { _streamKey, _tailKey };
            var values = new RedisValue[] { position.ToString(), minId.ToString() };
            return RunAsync(RedisScripts.Trim, keys, values);
        }

        public async Task WritePeerAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl)
        {
            var database = Database();
            var key = _peerKeyPrefix + peerId;

            var entries = PeerInfoFields.Write(fields);
            if (entries.Length > 0)
                await database.HashSetAsync(key, entries).ConfigureAwait(false);

            await database.KeyExpireAsync(key, ttl).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PeerInfo>> ListPeersAsync()
        {
            var database = Database();
            var server = _connection.Server();
            var peers = new List<PeerInfo>();

            await foreach (var key in server.KeysAsync(_options.Database, _peerKeyPrefix + "*"))
            {
                var name = key.ToString();
                var peerId = name.Substring(_peerKeyPrefix.Length);
                var entries = await database.HashGetAllAsync(key).ConfigureAwait(false);
                if (entries is null || entries.Length == 0)
                    continue;

                peers.Add(PeerInfoFields.Read(peerId, entries));
            }

            return peers;
        }

        private static IReadOnlyList<StreamEntry> Convert(RedisStreamEntry[] entries)
        {
            if (entries is null || entries.Length == 0)
                return Array.Empty<StreamEntry>();

            var result = new List<StreamEntry>(entries.Length);
            foreach (var entry in entries)
            {
                if (!StreamPosition.TryParse(entry.Id, out var id))
                    continue;

                var envelope = default(byte[]);
                foreach (var value in entry.Values)
                {
                    if ((string)value.Name == EnvelopeField)
                    {
                        envelope = (byte[])value.Value;
                        break;
                    }
                }

                if (envelope is not null)
                    result.Add(new StreamEntry(id, envelope));
            }

            return result;
        }

        public ValueTask DisposeAsync() => _connection.DisposeAsync();
    }
}
