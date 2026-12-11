// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Store
{
    // The writes that Redis runs as one step.
    internal static class RedisScripts
    {
        // KEYS: stream, tail. ARGV: envelope, wake channel.
        public const string Append = """
            local id = redis.call('XADD', KEYS[1], '*', 'env', ARGV[1])
            redis.call('SET', KEYS[2], id)
            redis.call('PUBLISH', ARGV[2], '')
            return id
            """;
    }
}
