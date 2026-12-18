// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    internal sealed class UnderButtonStrategy : PopupPlaceStrategy
    {
        public override bool JoinsItsButton => true;

        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceUnderButton(request);

        public override double GapOf(Control target) => ThemeResource.Get(target, "SpacingStitched", 0d);

        // The content width from the least width of the use, or the width of the button (see PopupWidth).
        public override PopupWidthLimits WidthLimitsOf(Control child, Rect? anchor, AvaloniaObject? options)
        {
            var limits = base.WidthLimitsOf(child, anchor, options);
            if (anchor is not { } button || options is null)
                return limits;

            var least = limits.Least;
            var leastWidth = PopupWidth.GetLeastWidth(options);
            if (!double.IsNaN(leastWidth))
                least = leastWidth;

            if (PopupWidth.GetMatchesButton(options))
                return new PopupWidthLimits(button.Width, button.Width);

            return new PopupWidthLimits(least, Math.Max(limits.Most, least));
        }
    }
}
