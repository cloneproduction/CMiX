// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator that plays over a Timing. The engine playhead reads the Timing through this interface.
    public interface ITimedModulator
    {
        Timing Timing { get; }
    }
}
