// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Store;

// The writes that Redis runs as one step. A write with a position returns nothing when the tail is below it.
internal static class RedisScripts
{
    private const string IsBehind = """
        local function isBehind(tailKey, position)
            local tail = redis.call('GET', tailKey)
            if not tail then return false end
            local tailTime, tailSequence = string.match(tail, '(%d+)%-(%d+)')
            local time, sequence = string.match(position, '(%d+)%-(%d+)')
            tailTime, tailSequence = tonumber(tailTime), tonumber(tailSequence)
            time, sequence = tonumber(time), tonumber(sequence)
            return tailTime < time or (tailTime == time and tailSequence < sequence)
        end

        """;

    // KEYS: stream, tail. ARGV: position, envelope, wake channel.
    public const string Append = IsBehind + """
        if isBehind(KEYS[2], ARGV[1]) then return false end
        local id = redis.call('XADD', KEYS[1], '*', 'env', ARGV[2])
        redis.call('SET', KEYS[2], id)
        redis.call('PUBLISH', ARGV[3], '')
        return id
        """;

    // The delete removes the fields of an earlier writer. KEYS: snapshot, tail. ARGV: position, then each field and its value.
    public const string WriteSnapshot = IsBehind + """
        if isBehind(KEYS[2], ARGV[1]) then return false end
        redis.call('DEL', KEYS[1])
        redis.call('HSET', KEYS[1], unpack(ARGV, 2))
        return 1
        """;

    // KEYS: stream, tail. ARGV: position, the lowest entry to keep.
    public const string Trim = IsBehind + """
        if isBehind(KEYS[2], ARGV[1]) then return false end
        return redis.call('XTRIM', KEYS[1], 'MINID', ARGV[2])
        """;

    // The delete removes the fields of the last write. KEYS: peer. ARGV: time to live in ms, then each field and its value.
    public const string WritePeer = """
        redis.call('DEL', KEYS[1])
        redis.call('HSET', KEYS[1], unpack(ARGV, 2))
        redis.call('PEXPIRE', KEYS[1], ARGV[1])
        return 1
        """;
}
