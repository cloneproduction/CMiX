// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Modulation.Modulators;

// Reads the numbers that the engine plays now for the outputs of a modulator. Only the UI thread calls it.
public sealed class ModulatorOutputReader
{
    private const string PlayheadOutput = "Playhead";

    private readonly EngineMessages _messages;
    private readonly TimeProvider _time;
    private readonly Dictionary<string, DecodedMessage> _decoded = [];

    public ModulatorOutputReader(EngineMessages messages, TimeProvider time)
    {
        _messages = messages;
        _time = time;
    }

    // The first number of a float output. Null when no fresh message holds a number.
    public float? FloatOf(Guid modulatorID, string outputName)
    {
        if (string.IsNullOrEmpty(outputName))
            return null;

        var decoded = FreshOutput(modulatorID, outputName);
        if (decoded?.Numbers is not { Length: > 0 } numbers)
            return null;

        return (float)numbers[0];
    }

    // The playhead of a modulator. Null when no fresh message holds a good phase and a good cycle.
    public ModulatorPlayhead PlayheadOf(Guid modulatorID)
    {
        var decoded = FreshOutput(modulatorID, PlayheadOutput);
        if (decoded?.Numbers is not [>= 0 and <= 1, >= 0 and < int.MaxValue] numbers)
            return null;

        var age = _time.GetElapsedTime(decoded.Message.ReceivedAt).TotalMilliseconds;
        return new ModulatorPlayhead(numbers[0], (int)numbers[1], age);
    }

    // Decodes a message only once, also a bad one. Null when there is no fresh message.
    private DecodedMessage FreshOutput(Guid modulatorID, string outputName)
    {
        var name = $"modulators:ModulatorOutput:{modulatorID}:{outputName}";
        var message = _messages.Fresh(name);
        if (message is null)
            return null;

        if (_decoded.TryGetValue(name, out var decoded) && ReferenceEquals(decoded.Message, message))
            return decoded;

        decoded = new DecodedMessage(message, NumbersOf(message.Payload));
        _decoded[name] = decoded;
        return decoded;
    }

    // The payload is the time of the engine and the list of numbers. Null for another format.
    // A list of float also reads as double.
    private static double[] NumbersOf(byte[] payload)
    {
        try
        {
            var (_, numbers) = MessagePackSerialization.Deserialize<(double, double[])>(new ReadOnlyMemory<byte>(payload));
            return numbers;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, double[] Numbers);
}
