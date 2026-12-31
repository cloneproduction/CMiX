// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Modulation.Modulators;

// Reads the values that the engine plays now for the outputs of a modulator. Only the UI thread calls it.
public sealed class ModulatorOutputReader
{
    private readonly EngineMessages _messages;
    private readonly Dictionary<(string Name, Type Type), DecodedMessage> _decoded = [];

    public ModulatorOutputReader(EngineMessages messages)
    {
        _messages = messages;
    }

    // The first value of an output. Null when no fresh message holds a value of this type.
    // Decodes a message only once per type, also a bad one.
    public T? ValueOf<T>(Guid modulatorID, string outputName) where T : struct
    {
        if (string.IsNullOrEmpty(outputName))
            return null;

        var name = $"modulators:ModulatorOutput:{modulatorID}:{outputName}";
        var message = _messages.Fresh(name);
        if (message is null)
            return null;

        var key = (name, typeof(T));
        if (_decoded.TryGetValue(key, out var decoded) && ReferenceEquals(decoded.Message, message))
            return (T?)decoded.Value;

        var value = FirstValueOf<T>(message.Payload);
        _decoded[key] = new DecodedMessage(message, value);
        return value;
    }

    // The payload is the time of the engine and the list of values. Null for another format, and for an empty list.
    private static T? FirstValueOf<T>(byte[] payload) where T : struct
    {
        try
        {
            var (_, values) = MessagePackSerialization.Deserialize<(double, T[])>(new ReadOnlyMemory<byte>(payload));
            if (values is not { Length: > 0 })
                return null;

            return values[0];
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, object Value);
}
