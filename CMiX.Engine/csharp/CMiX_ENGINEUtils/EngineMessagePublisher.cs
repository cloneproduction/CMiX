// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reactive.Subjects;
using VL.IO.Redis;
using VL.Model;

namespace CMiX.Engine.Networking;

// Sends a list of numbers to the Studio under a name, once per call. Sync calls it once per frame. Only the primary engine sends.
[ProcessNode]
public sealed class EngineMessagePublisher : IDisposable
{
    private readonly Publish<Spread<double>> _publish;
    private readonly Subject<Spread<double>> _messages = new();

    private string? _activationSpace;
    private string? _name;
    private string? _redisChannel;

    public EngineMessagePublisher([Pin(Visibility = PinVisibility.Hidden)] NodeContext nodeContext)
    {
        _publish = new Publish<Spread<double>>(nodeContext);
    }

    public void Dispose()
    {
        _publish.Dispose();
        _messages.Dispose();
    }

    /// <param name="client">Redis client</param>
    /// <param name="activationSpace">Prefix of the Redis pub/sub channel. Not set or empty: sends nothing</param>
    /// <param name="isPrimary">True on the primary engine, false on the other engines</param>
    /// <param name="name">Name of the message, the last part of the Redis pub/sub channel. Not set or empty: sends nothing</param>
    /// <param name="values">The numbers to send. Not set or empty: sends nothing</param>
    public void Update(
        RedisClient? client,
        string? activationSpace,
        bool isPrimary,
        string? name,
        Spread<double>? values)
    {
        NameChannel(activationSpace, name);
        _publish.Update(isPrimary ? client : null, _redisChannel, _messages, new Optional<SerializationFormat>(SerializationFormat.MessagePack));

        if (values is null || values.Count == 0)
            return;

        _messages.OnNext(values);
    }

    private void NameChannel(string? activationSpace, string? name)
    {
        if (activationSpace == _activationSpace && name == _name)
            return;

        _activationSpace = activationSpace;
        _name = name;
        _redisChannel = null;
        if (!string.IsNullOrEmpty(activationSpace) && !string.IsNullOrEmpty(name))
            _redisChannel = $"{activationSpace}:engine:{name}";
    }
}
