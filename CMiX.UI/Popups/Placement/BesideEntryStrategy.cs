// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Popups.Placement
{
    internal sealed class BesideEntryStrategy : PopupPlaceStrategy
    {
        public override PlacementResult Place(PlacementRequest request) => PopupPlacement.PlaceBesideEntry(request);

        // The first visible entry: a control with PopupPressDrag.IsEntry or a search field.
        public override Control? AnchorEntryOf(Control content, PopupAnchor anchor) =>
            content.GetVisualDescendants().OfType<Control>().FirstOrDefault(entry => entry.IsVisible && (PopupPressDrag.GetIsEntry(entry) || entry is TextBox));

        // The top of the first entry.
        public override double EntryOffset(Control? entry, Control content, Size card, Thickness shadow)
        {
            if (entry?.TranslatePoint(default, content) is { } top)
                return top.Y - shadow.Top;

            return 0;
        }

        // A target entry in a popup card gives the anchor the width of that card.
        public override PopupAnchor AnchorOfPopup(Control target)
        {
            if (PopupAnchoring.CardAround(target) is { } card)
                return PopupAnchor.Entry(target, card);

            return PopupAnchor.Button(target);
        }
    }
}
