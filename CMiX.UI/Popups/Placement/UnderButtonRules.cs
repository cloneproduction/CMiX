// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Themes;

namespace CMiX.UI.Popups.Placement
{
    internal sealed class UnderButtonRules : PopupPlaceRules
    {
        public override bool JoinsItsButton => true;

        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceUnderButton(request);

        public override double GapOf(Control target) => ThemeResource.Get(target, "SpacingStitched", 0d);
    }
}
