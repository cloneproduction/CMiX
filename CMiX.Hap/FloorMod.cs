// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap;

// The remainder of a division that is never negative: from 0 up to the divisor, for a divisor above 0.
internal static class FloorMod
{
    public static long Of(long value, long divisor)
    {
        var remainder = value % divisor;
        if (remainder < 0)
            return remainder + divisor;
        return remainder;
    }

    // A very small negative value plus the divisor rounds to the divisor: that gives 0.
    public static double Of(double value, double divisor)
    {
        var remainder = value % divisor;
        if (remainder < 0)
            remainder += divisor;
        if (remainder >= divisor)
            return 0;
        return remainder;
    }
}
