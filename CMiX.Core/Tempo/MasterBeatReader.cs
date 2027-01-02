// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.LiveValues;

namespace CMiX.Core.Tempo;

// Reads the beats that the engine has played.
public sealed class MasterBeatReader
{
    private static readonly TimeSpan LostAfter = TimeSpan.FromSeconds(1);

    private readonly EngineMessageReader _messages;
    private readonly MasterBeat _masterBeat;

    public MasterBeatReader(EngineMessageReader messages, MasterBeat masterBeat)
    {
        _messages = messages;
        _masterBeat = masterBeat;
    }

    // The beats of the engine at this moment, with the fraction. Null when no fresh message holds a good number.
    // Only the UI thread calls it.
    public double? Beats()
    {
        if (_messages.Read<double>("beat") is not { Value: >= 0 and < double.PositiveInfinity } message)
            return null;

        return message.Value + BeatsIn(message.AgeMilliseconds);
    }

    // True when a beat came before, and none came for 1 s. False before the first beat.
    public bool IsLost() => _messages.AgeOf("beat") >= LostAfter;

    // The age of the message in beats. In Pause the engine holds, so the age does not count.
    private double BeatsIn(double ageMilliseconds)
    {
        var period = _masterBeat.Period.Value;
        if (_masterBeat.Pause.Value || !(period > 0))
            return 0;

        return ageMilliseconds / period;
    }
}
