// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation;

namespace CMiX.Core.Modulation.Modulators;

// A modulator that plays over a Timing. The engine playhead reads the Timing, the graph of the Studio reads PlayheadAt.
public interface ITimedModulator : IControl
{
    Timing Timing { get; }

    // The place of the playhead, from 0 to 1, at a time of the clock of the Studio. NaN when the length is not known.
    double PlayheadAt(double elapsedMilliseconds);
}
