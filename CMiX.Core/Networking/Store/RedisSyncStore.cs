// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using StackExchange.Redis;
using CMiX.Core.Networking.Workers;
using RedisStreamEntry = StackExchange.Redis.StreamEntry;

namespace CMiX.Core.Networking.Store
{
    // The Redis implementation of the store. Keys live under one configurable prefix, so several
    // projects can share one server.
    public sealed class RedisSyncStore : ISyncStore
    {
        private const string SnapshotModelField = "model";
        private const string SnapshotStreamIdField = "streamId";
        private const string SnapshotWrittenByField = "writtenBy";
        private const string SnapshotWrittenAtField = "writtenAt";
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
            if (entries == null || entries.Length == 0)
                return null;

            var model = default(byte[]);
            var streamId = StreamPosition.Zero;
            var writtenBy = string.Empty;
            var writtenAt = default(DateTime);
            var protocol = 1;

            foreach (var entry in entries)
            {
                switch ((string)entry.Name)
                {
                    case SnapshotModelField:
                        model = (byte[])entry.Value;
                        break;
                    case SnapshotStreamIdField:
                        StreamPosition.TryParse(entry.Value, out streamId);
                        break;
                    case SnapshotWrittenByField:
                        writtenBy = entry.Value;
                        break;
                    case SnapshotWrittenAtField:
                        DateTime.TryParse(entry.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out writtenAt);
                        break;
                    case SyncProtocol.Field:
                        protocol = ProtocolOf(entry.Value);
                        break;
                }
            }

            if (model == null)
                return null;

            return new Snapshot(model, streamId, writtenBy, writtenAt, protocol);
        }

        // A field that is not a number reads as version 1, as a missing field does.
        private static int ProtocolOf(RedisValue value)
        {
            if (int.TryParse((string)value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var protocol))
                return protocol;

            return 1;
        }

        public async Task<StreamPosition> ReadSnapshotIdAsync()
        {
            var value = await Database().HashGetAsync(_snapshotKey, SnapshotStreamIdField).ConfigureAwait(false);
            return StreamPosition.TryParse(value, out var id) ? id : StreamPosition.Zero;
        }

        public async Task<int?> ReadSnapshotProtocolAsync()
        {
            var fields = new RedisValue[] { SnapshotStreamIdField, SyncProtocol.Field };
            var values = await Database().HashGetAsync(_snapshotKey, fields).ConfigureAwait(false);
            if (values[0].IsNull) return null;

            return ProtocolOf(values[1]);
        }

        public Task WriteSnapshotAsync(Snapshot snapshot)
        {
            var entries = new[]
            {
                new HashEntry(SnapshotModelField, snapshot.Model),
                new HashEntry(SnapshotStreamIdField, snapshot.StreamId.ToString()),
                new HashEntry(SnapshotWrittenByField, snapshot.WrittenBy ?? string.Empty),
                new HashEntry(SnapshotWrittenAtField, snapshot.WrittenAt.ToString("o", CultureInfo.InvariantCulture)),
                new HashEntry(SyncProtocol.Field, SyncProtocol.Version)
            };

            // The delete and the set run as one step, so no field of an earlier writer stays in the hash.
            var transaction = Database().CreateTransaction();
            _ = transaction.KeyDeleteAsync(_snapshotKey);
            _ = transaction.HashSetAsync(_snapshotKey, entries);
            return transaction.ExecuteAsync();
        }

        public async Task<StreamPosition> AppendAsync(byte[] envelope)
        {
            var database = Database();
            var id = await database.StreamAddAsync(_streamKey, EnvelopeField, envelope).ConfigureAwait(false);
            // The tail key spares every reader an XINFO of the stream. One connection keeps the
            // order, so no reader is woken before the key holds the new ID.
            await database.StringSetAsync(_tailKey, id).ConfigureAwait(false);
            await database.PublishAsync(_wakeChannel, RedisValue.EmptyString).ConfigureAwait(false);
            return StreamPosition.Parse(id);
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
            if (entries == null || entries.Length == 0)
                return StreamPosition.Zero;

            if (!StreamPosition.TryParse(entries[0].Id, out var id))
                return StreamPosition.Zero;

            // Fills the key so the next reader skips this fallback. Any peer may do this, because
            // the value is the same for all.
            await database.StringSetAsync(_tailKey, entries[0].Id).ConfigureAwait(false);
            return id;
        }

        // XTRIM goes through ExecuteAsync because the typed API only offers MAXLEN.
        public Task TrimAsync(StreamPosition minId)
            => Database().ExecuteAsync("XTRIM", _streamKey, "MINID", minId.ToString());

        public async Task HeartbeatAsync(string peerId, IReadOnlyDictionary<string, string> fields, TimeSpan ttl)
        {
            var database = Database();
            var key = _peerKeyPrefix + peerId;

            var entries = fields.Select(pair => new HashEntry(pair.Key, pair.Value ?? string.Empty)).ToArray();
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
                if (entries == null || entries.Length == 0)
                    continue;

                peers.Add(ToPeerInfo(peerId, entries));
            }

            return peers;
        }

        private static PeerInfo ToPeerInfo(string peerId, HashEntry[] entries)
        {
            var name = string.Empty;
            var role = string.Empty;
            var host = string.Empty;
            var lastAppliedId = StreamPosition.Zero;
            var protocol = 1;

            foreach (var entry in entries)
            {
                switch ((string)entry.Name)
                {
                    case "name":
                        name = entry.Value;
                        break;
                    case "role":
                        role = entry.Value;
                        break;
                    case "host":
                        host = entry.Value;
                        break;
                    case "lastAppliedId":
                        if (!StreamPosition.TryParse(entry.Value, out lastAppliedId))
                            lastAppliedId = StreamPosition.Zero;
                        break;
                    case SyncProtocol.Field:
                        protocol = ProtocolOf(entry.Value);
                        break;
                }
            }

            return new PeerInfo(peerId, name, role, host, lastAppliedId, protocol);
        }

        private static IReadOnlyList<StreamEntry> Convert(RedisStreamEntry[] entries)
        {
            if (entries == null || entries.Length == 0)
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

                if (envelope != null)
                    result.Add(new StreamEntry(id, envelope));
            }

            return result;
        }

        public ValueTask DisposeAsync() => _connection.DisposeAsync();
    }
}
