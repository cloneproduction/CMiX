// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reactive.Subjects;
using VL.IO.Redis;
using VL.Model;

namespace CMiX.Engine.Networking;

// Sends a list of numbers to the Studio under a name, once per frame. EngineMessageConnection says where. Only the primary engine sends.
[ProcessNode]
public sealed class EngineMessagePublisher : IDisposable
{
    private readonly EngineMessageTarget _target;
    private readonly Publish<Spread<double>> _publish;
    private readonly Subject<Spread<double>> _messages = new();

    private string? _activationSpace;
    private string? _name;
    private string? _redisChannel;

    public EngineMessagePublisher([Pin(Visibility = PinVisibility.Hidden)] NodeContext nodeContext)
    {
        _target = EngineMessageTarget.Of(nodeContext);
        _publish = new Publish<Spread<double>>(nodeContext);
    }

    public void Dispose()
    {
        _publish.Dispose();
        _messages.Dispose();
    }

    /// <param name="name">Name of the message, the last part of the Redis pub/sub channel. Only the first message of a name goes out in a frame. Not set or empty: sends nothing</param>
    /// <param name="values">The numbers to send. Not set or empty: sends nothing</param>
    public void Update(string? name, Spread<double>? values)
    {
        NameChannel(name);
        _publish.Update(_target.Client, _redisChannel, _messages, new Optional<SerializationFormat>(SerializationFormat.MessagePack));

        if (string.IsNullOrEmpty(name) || values is null || values.Count == 0 || !_target.TakeName(name))
            return;

        _messages.OnNext(values);
    }

    private void NameChannel(string? name)
    {
        if (name == _name && _target.ActivationSpace == _activationSpace)
            return;

        _name = name;
        _activationSpace = _target.ActivationSpace;
        _redisChannel = null;
        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(_activationSpace))
            _redisChannel = $"{_activationSpace}:engine:{name}";
    }
}
