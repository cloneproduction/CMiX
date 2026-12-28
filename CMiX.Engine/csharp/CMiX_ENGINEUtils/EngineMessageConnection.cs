// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using VL.IO.Redis;
using VL.Model;

namespace CMiX.Engine.Networking;

// Tells each EngineMessagePublisher where to send, and starts its frame. Place it one time, and call it once per frame.
[ProcessNode]
public sealed class EngineMessageConnection : IDisposable
{
    private readonly EngineMessageTarget _target;

    public EngineMessageConnection([Pin(Visibility = PinVisibility.Hidden)] NodeContext nodeContext)
    {
        _target = EngineMessageTarget.Of(nodeContext);
    }

    public void Dispose()
    {
        _target.StartFrame(null, null);
    }

    /// <param name="client">Redis client</param>
    /// <param name="activationSpace">Prefix of the Redis pub/sub channels. Not set or empty: sends nothing</param>
    /// <param name="isPrimary">True on the primary engine, false on the other engines</param>
    public void Update(RedisClient? client, string? activationSpace, bool isPrimary)
    {
        _target.StartFrame(isPrimary ? client : null, activationSpace);
    }
}
