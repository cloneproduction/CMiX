// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Modulation.Modulators;

// Reads the numbers that the engine plays now for the outputs of a modulator. Only the UI thread calls it.
public sealed class ModulatorOutputReader
{
    private readonly EngineMessages _messages;
    private readonly Dictionary<string, DecodedMessage> _decoded = [];

    public ModulatorOutputReader(EngineMessages messages)
    {
        _messages = messages;
    }

    // The first number of a float output. Null when no fresh message holds a number.
    // Decodes a message only once, also a bad one.
    public float? FloatOf(Guid modulatorID, string outputName)
    {
        if (string.IsNullOrEmpty(outputName))
            return null;

        var name = $"modulators:ModulatorOutput:{modulatorID}:{outputName}";
        var message = _messages.Fresh(name);
        if (message is null)
            return null;

        if (_decoded.TryGetValue(name, out var decoded) && ReferenceEquals(decoded.Message, message))
            return decoded.Number;

        var number = FirstNumberOf(message.Payload);
        _decoded[name] = new DecodedMessage(message, number);
        return number;
    }

    // The payload is the time of the engine and the list of numbers. Null for another format, and for an empty list.
    private static float? FirstNumberOf(byte[] payload)
    {
        try
        {
            var (_, numbers) = MessagePackSerialization.Deserialize<(double, float[])>(new ReadOnlyMemory<byte>(payload));
            if (numbers is not { Length: > 0 })
                return null;

            return numbers[0];
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, float? Number);
}
