// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Foundation.Networking;

// Reads the messages that the engine sends by name. Only the UI thread calls it.
public sealed class EngineMessageReader
{
    private readonly EngineMessages _messages;
    private readonly TimeProvider _time;
    private readonly Dictionary<(string Name, Type Type), DecodedMessage> _decoded = [];

    public EngineMessageReader(EngineMessages messages, TimeProvider time)
    {
        _messages = messages;
        _time = time;
    }

    // The newest value of a name, with the age of the message. Null when no fresh message holds a value of the type T.
    public EngineValue<T> Read<T>(string name)
    {
        var message = _messages.Fresh($"{EngineMessages.NamedPrefix}{name}");
        if (message is null)
            return null;

        if (ValueOf<T>(name, message) is not T value)
            return null;

        return new EngineValue<T>(value, _time.GetElapsedTime(message.ReceivedAt).TotalMilliseconds);
    }

    // The age of the newest message of a name, also of a bad one. Null when none came since the start.
    public TimeSpan? AgeOf(string name) => _messages.AgeOf($"{EngineMessages.NamedPrefix}{name}");

    // Decodes a message only once for each type, also a bad one.
    private object ValueOf<T>(string name, LatestMessage message)
    {
        var key = (name, typeof(T));
        if (_decoded.TryGetValue(key, out var decoded) && ReferenceEquals(decoded.Message, message))
            return decoded.Value;

        var value = Decode<T>(message.Payload);
        _decoded[key] = new DecodedMessage(message, value);
        return value;
    }

    // Null for damaged bytes and for another type.
    private static object Decode<T>(byte[] payload)
    {
        try
        {
            return MessagePackSerialization.Deserialize<T>(new ReadOnlyMemory<byte>(payload));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, object Value);
}
