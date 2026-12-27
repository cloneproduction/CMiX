// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Tempo;

// Reads the beats that the engine has played.
public sealed class MasterBeatReader
{
    private const string Name = "beat";

    private readonly EngineMessages _messages;
    private readonly MasterBeat _masterBeat;
    private readonly TimeProvider _time;
    private LatestMessage _decodedMessage;
    private double? _decodedBeats;

    public MasterBeatReader(EngineMessages messages, MasterBeat masterBeat, TimeProvider time)
    {
        _messages = messages;
        _masterBeat = masterBeat;
        _time = time;
    }

    // The beats of the engine at this moment, with the fraction. Null when no fresh message holds a good number.
    // Only the UI thread calls it.
    public double? Beats()
    {
        var message = _messages.Fresh(Name);
        if (message is null)
            return null;

        return BeatsOf(message) + BeatsSince(message);
    }

    // The age of the message in beats. In Pause the engine holds, so the age does not count.
    private double BeatsSince(LatestMessage message)
    {
        var period = _masterBeat.Period.Value;
        if (_masterBeat.Pause.Value || !(period > 0))
            return 0;

        return _time.GetElapsedTime(message.ReceivedAt).TotalMilliseconds / period;
    }

    // Decodes a message only once, also a bad one.
    private double? BeatsOf(LatestMessage message)
    {
        if (ReferenceEquals(_decodedMessage, message))
            return _decodedBeats;

        _decodedBeats = NumberOf(message.Payload);
        _decodedMessage = message;
        return _decodedBeats;
    }

    // The payload is one number. Null for another format, and for a number that is not finite or is negative.
    private static double? NumberOf(byte[] payload)
    {
        try
        {
            var number = MessagePackSerialization.Deserialize<double>(new ReadOnlyMemory<byte>(payload));
            if (!double.IsFinite(number) || number < 0)
                return null;

            return number;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
