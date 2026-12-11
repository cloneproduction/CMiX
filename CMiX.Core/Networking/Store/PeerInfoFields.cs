// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using StackExchange.Redis;

namespace CMiX.Core.Networking.Store
{
    // The fields of the hash of one peer in Redis.
    internal static class PeerInfoFields
    {
        private const string Name = "name";
        private const string Role = "role";
        private const string Host = "host";
        private const string LastAppliedId = "lastAppliedId";

        // The fields of this peer. The store takes them as text.
        public static IReadOnlyDictionary<string, string> Of(string name, string role, StreamPosition lastAppliedId) => new Dictionary<string, string>
        {
            [Name] = name,
            [Role] = role,
            [Host] = Environment.MachineName,
            [LastAppliedId] = lastAppliedId.ToString(),
            [SyncProtocol.Field] = SyncProtocol.Version.ToString(CultureInfo.InvariantCulture)
        };

        public static HashEntry[] Write(IReadOnlyDictionary<string, string> fields)
            => fields.Select(pair => new HashEntry(pair.Key, pair.Value ?? string.Empty)).ToArray();

        public static PeerInfo Read(string peerId, HashEntry[] entries)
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
                    case Name:
                        name = entry.Value;
                        break;
                    case Role:
                        role = entry.Value;
                        break;
                    case Host:
                        host = entry.Value;
                        break;
                    case LastAppliedId:
                        if (!StreamPosition.TryParse(entry.Value, out lastAppliedId))
                            lastAppliedId = StreamPosition.Zero;
                        break;
                    case SyncProtocol.Field:
                        protocol = SyncProtocol.Parse(entry.Value);
                        break;
                }
            }

            return new PeerInfo(peerId, name, role, host, lastAppliedId, protocol);
        }
    }
}
