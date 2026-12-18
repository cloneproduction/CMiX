// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Popups.Placement
{
    internal sealed class CenterOfWindowRules : PopupPlaceRules
    {
        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceCenterOfWindow(request);
    }
}
