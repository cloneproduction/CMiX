// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Engine.Machine;

// The times of all the cores since the start of Windows, in units of 100 ns. The kernel time includes the idle time.
internal sealed record ProcessorTimes(long Idle, long Kernel, long User)
{
    // Null when no time passed.
    public double? BusyPercentSince(ProcessorTimes earlier)
    {
        var total = Kernel - earlier.Kernel + User - earlier.User;
        if (total <= 0)
            return null;

        var idle = Idle - earlier.Idle;
        return Math.Clamp(100.0 * (total - idle) / total, 0, 100);
    }
}
