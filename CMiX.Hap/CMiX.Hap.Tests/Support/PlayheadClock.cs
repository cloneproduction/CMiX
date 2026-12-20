// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Tests.Support;

// Time tables and times of the shared clock for the playhead tests.
internal static class PlayheadClock
{
    public const long Timescale = 30000;

    // A time of the shared clock far from 0, as the seconds of the day at noon.
    public const double Start = 43200;

    // Frames of 1000 ticks at the timescale 30000: 30 frames per second.
    public static TimeTable ThirtyFps(long frames) => TimeTable.FromEntries([new TimeEntry(frames, 1000)]);

    // The time in the middle of a frame interval of 30 fps, after Start.
    public static double MiddleOf(long interval) => Start + (interval + 0.5) / 30.0;
}
