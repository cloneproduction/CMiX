// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.LiveValues;

namespace CMiX.Core.Modulation.Modulators;

// Reads the place that the engine plays now in the loop of a modulator. Only the UI thread calls it.
public sealed class ModulatorPlayheadReader
{
    private readonly EngineMessageReader _messages;

    public ModulatorPlayheadReader(EngineMessageReader messages)
    {
        _messages = messages;
    }

    // Null when no fresh message holds a good phase and a good cycle.
    public ModulatorPlayhead PlayheadOf(Guid modulatorID)
    {
        if (_messages.Read<double[]>($"playhead:{modulatorID}") is not { Value: [>= 0 and <= 1, >= 0 and < int.MaxValue, ..] numbers } message)
            return null;

        return new ModulatorPlayhead(numbers[0], (int)numbers[1], message.AgeMilliseconds);
    }
}
