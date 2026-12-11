// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using StackExchange.Redis;

namespace CMiX.Core.Networking.Store
{
    // The fields of the snapshot hash in Redis.
    internal static class SnapshotFields
    {
        public const string StreamId = "streamId";

        private const string Model = "model";
        private const string WrittenBy = "writtenBy";
        private const string WrittenAt = "writtenAt";

        public static HashEntry[] Write(Snapshot snapshot) => new[]
        {
            new HashEntry(Model, snapshot.Model),
            new HashEntry(StreamId, snapshot.StreamId.ToString()),
            new HashEntry(WrittenBy, snapshot.WrittenBy ?? string.Empty),
            new HashEntry(WrittenAt, snapshot.WrittenAt.ToString("o", CultureInfo.InvariantCulture)),
            new HashEntry(SyncProtocol.Field, SyncProtocol.Version)
        };

        // Null when the hash is empty or has no model.
        public static Snapshot Read(HashEntry[] entries)
        {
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
                    case Model:
                        model = (byte[])entry.Value;
                        break;
                    case StreamId:
                        StreamPosition.TryParse(entry.Value, out streamId);
                        break;
                    case WrittenBy:
                        writtenBy = entry.Value;
                        break;
                    case WrittenAt:
                        DateTime.TryParse(entry.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out writtenAt);
                        break;
                    case SyncProtocol.Field:
                        protocol = SyncProtocol.Parse(entry.Value);
                        break;
                }
            }

            if (model == null)
                return null;

            return new Snapshot(model, streamId, writtenBy, writtenAt, protocol);
        }
    }
}
