// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Popups.Placement
{
    // The rules of one popup place.
    internal abstract class PopupPlaceRules
    {
        private static readonly PopupPlaceRules UnderCursor = new UnderCursorRules();
        private static readonly PopupPlaceRules UnderButton = new UnderButtonRules();
        private static readonly PopupPlaceRules BesideEntry = new BesideEntryRules();
        private static readonly PopupPlaceRules CenterOfWindow = new CenterOfWindowRules();

        public static PopupPlaceRules Of(PopupPlace place) => place switch
        {
            PopupPlace.UnderButton => UnderButton,
            PopupPlace.BesideEntry => BesideEntry,
            PopupPlace.CenterOfWindow => CenterOfWindow,
            _ => UnderCursor,
        };

        public abstract PlacementResult Place(PlacementRequest request);
    }
}
