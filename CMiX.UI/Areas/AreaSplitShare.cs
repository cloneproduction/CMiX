// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.UI.Areas
{
    // The share of a split: the part of the two sizes that the first cell takes.
    public static class AreaSplitShare
    {
        // Null when the two sizes give no share.
        internal static double? RatioOf(double first, double second)
        {
            var total = first + second;
            if (total == 0)
                return null;

            var ratio = first / total;
            if (!IsShare(ratio))
                return null;

            return ratio;
        }

        public static bool IsShare(double value) => value > 0 && value < 1;

        internal static GridLength FirstLength(double ratio) => new GridLength(ratio, GridUnitType.Star);

        internal static GridLength SecondLength(double ratio) => new GridLength(1 - ratio, GridUnitType.Star);
    }
}
