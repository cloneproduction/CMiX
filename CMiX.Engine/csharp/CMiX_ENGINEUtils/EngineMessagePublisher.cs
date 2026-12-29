// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reactive.Subjects;
using MessagePack;
using Microsoft.Extensions.Logging;
using VL.IO.Redis;
using VL.Model;

namespace CMiX.Engine.Networking;

// Sends a message to the Studio, once per call. Sync calls it once per frame. Only the primary engine sends.
[ProcessNode]
public sealed class EngineMessagePublisher : IDisposable
{
    private readonly ILogger _logger;
    private readonly Publish<byte[]> _publish;
    private readonly Subject<byte[]> _payloads = new();
    private readonly HashSet<string> _failedNames = [];

    private string? _activationSpace;
    private string? _name;
    private Guid _sourceID;
    private string? _redisChannel;

    public EngineMessagePublisher([Pin(Visibility = PinVisibility.Hidden)] NodeContext nodeContext)
    {
        _logger = nodeContext.GetLogger();
        _publish = new Publish<byte[]>(nodeContext);
    }

    public void Dispose()
    {
        _publish.Dispose();
        _payloads.Dispose();
    }

    /// <param name="client">Redis client</param>
    /// <param name="activationSpace">Prefix of the Redis pub/sub channel. Not set or empty: sends nothing</param>
    /// <param name="isPrimary">True on the primary engine, false on the other engines</param>
    /// <param name="sourceID">ID of the source of the message, the last part of the Redis pub/sub channel. Not set: the message is about the whole engine</param>
    /// <param name="message">The message to send. Not set or with no name: sends nothing</param>
    public void Update(
        RedisClient? client,
        string? activationSpace,
        bool isPrimary,
        Guid sourceID,
        EngineMessage? message)
    {
        var primaryClient = isPrimary ? client : null;
        NameChannel(activationSpace, message?.Name, sourceID);
        _publish.Update(primaryClient, _redisChannel, _payloads, new Optional<SerializationFormat>(SerializationFormat.Raw));

        if (primaryClient is null || _redisChannel is null || message is null)
            return;

        Send(message);
    }

    // An exception here would stop Sync, so a value that MessagePack cannot write goes to the log.
    private void Send(EngineMessage message)
    {
        byte[] payload;
        try
        {
            payload = message.ToPayload();
        }
        catch (MessagePackSerializationException exception)
        {
            LogFailure(message.Name, exception);
            return;
        }

        _failedNames.Remove(message.Name);
        _payloads.OnNext(payload);
    }

    // Logs one time for each name, until a good value of this name goes out.
    private void LogFailure(string name, MessagePackSerializationException exception)
    {
        if (_failedNames.Add(name))
            _logger.LogError(exception, "EngineMessagePublisher: cannot send the message {Name}", name);
    }

    private void NameChannel(string? activationSpace, string? name, Guid sourceID)
    {
        if (activationSpace == _activationSpace && name == _name && sourceID == _sourceID)
            return;

        _activationSpace = activationSpace;
        _name = name;
        _sourceID = sourceID;
        _redisChannel = null;
        if (string.IsNullOrEmpty(activationSpace) || string.IsNullOrEmpty(name))
            return;

        _redisChannel = $"{activationSpace}:engine:{name}";
        if (sourceID != Guid.Empty)
            _redisChannel += $":{sourceID}";
    }
}
