// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// One entry of the stts atom: SampleCount samples that each last SampleDelta media ticks.
internal readonly record struct TimeEntry(long SampleCount, long SampleDelta);
