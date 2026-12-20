// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// Binary search in an array of values that never go down.
internal static class SortedSearch
{
    // The last index whose value is at or before target. The first value must be at or before target.
    public static int LastIndexAtOrBefore(long[] values, long target)
    {
        var low = 0;
        var high = values.Length - 1;
        while (low < high)
        {
            var middle = low + (high - low + 1) / 2;
            if (values[middle] <= target)
                low = middle;
            else
                high = middle - 1;
        }
        return low;
    }
}
