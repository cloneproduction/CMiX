// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The place from which the playhead extrapolates its position with the shared clock.
// Time is in seconds of the shared clock. Ticks is the position on the unfolded media line, in ticks of the track.
// Speed is 0 while paused. An ended anchor holds its position. Generation counts the jumps: a seek and a restart.
internal sealed record PlayheadAnchor(
    long Generation,
    double Time,
    long Ticks,
    PlayDirection Direction,
    double Speed,
    bool Ended);
