// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Positioning
{
    // The side of a place whose corners a part keeps. Start is the left side, End is the right side and Top is the top side.
    // TopStart keeps only the top left corner. TopEnd keeps only the top right corner.
    // Bottom, BottomStart and BottomEnd keep the same corners on the bottom side.
    public enum CornerSide
    {
        All,
        Start,
        End,
        Top,
        TopStart,
        TopEnd,
        Bottom,
        BottomStart,
        BottomEnd,
    }
}
