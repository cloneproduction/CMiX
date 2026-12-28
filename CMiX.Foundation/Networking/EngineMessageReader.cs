// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Foundation.Networking;

// Reads the lists of numbers that the engine sends by name. Only the UI thread calls it.
public sealed class EngineMessageReader
{
    private readonly EngineMessages _messages;
    private readonly TimeProvider _time;
    private readonly Dictionary<string, DecodedMessage> _decoded = [];

    public EngineMessageReader(EngineMessages messages, TimeProvider time)
    {
        _messages = messages;
        _time = time;
    }

    // The newest numbers of a name, with the age of the message. Null when no fresh message holds a list of numbers.
    public EngineNumbers Read(string name)
    {
        var message = _messages.Fresh($"{EngineMessages.NumbersPrefix}{name}");
        if (message is null)
            return null;

        var values = ValuesOf(name, message);
        if (values is null)
            return null;

        return new EngineNumbers(values, _time.GetElapsedTime(message.ReceivedAt).TotalMilliseconds);
    }

    // Decodes a message only once, also a bad one.
    private double[] ValuesOf(string name, LatestMessage message)
    {
        if (_decoded.TryGetValue(name, out var decoded) && ReferenceEquals(decoded.Message, message))
            return decoded.Values;

        var values = Decode(message.Payload);
        _decoded[name] = new DecodedMessage(message, values);
        return values;
    }

    // Null for another format.
    private static double[] Decode(byte[] payload)
    {
        try
        {
            return MessagePackSerialization.Deserialize<double[]>(new ReadOnlyMemory<byte>(payload));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, double[] Values);
}
