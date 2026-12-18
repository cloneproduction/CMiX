// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Popups.Placement
{
    public static class PopupSides
    {
        public static PopupSide Opposite(this PopupSide side) => side switch
        {
            PopupSide.Top => PopupSide.Bottom,
            PopupSide.Bottom => PopupSide.Top,
            PopupSide.Left => PopupSide.Right,
            _ => PopupSide.Left,
        };

        // True for the top and the bottom side: the card is above or below the anchor.
        public static bool IsVertical(this PopupSide side) => side is PopupSide.Top or PopupSide.Bottom;
    }
}
