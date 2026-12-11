// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Areas
{
    // The share of a split: the part of the two sizes that the first area takes.
    public static class AreaSplitShare
    {
        public static bool IsShare(double value) => value > 0 && value < 1;
    }
}
