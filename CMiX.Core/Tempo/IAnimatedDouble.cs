// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tempo;

public interface IAnimatedDouble
{
    double AnimationPosition { get; }

    // The fraction of the period, from 0 to 1. It rises steadily through one period.
    double Phase { get; }

    // The number of whole periods that the beat has played since the last Resync.
    int Loops { get; }

    // The length of one period, in milliseconds.
    double Period { get; }

    // The time of the clock at the last tick, in milliseconds. It does not wrap and never goes back, also when the tempo changes.
    double ElapsedMilliseconds { get; }

    // The time of the clock at the last Resync of the master beat, in milliseconds. 0 before the first Resync.
    double ResyncMilliseconds { get; }

    // True when the beat of the engine came before, and none came for 1 s. The clock of the Studio then moves this beat.
    bool IsEngineBeatLost { get; }
    event EventHandler PositionChanged;
}
