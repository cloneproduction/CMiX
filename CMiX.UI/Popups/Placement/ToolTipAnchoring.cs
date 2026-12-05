// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using CMiX.UI.Popups.Frames;

namespace CMiX.UI.Popups.Placement
{
    // Puts the tooltip of a control where PopupPlacement says (the rule is in docs/DEVELOPMENT.md).
    public sealed class ToolTipAnchoring
    {
        // The side of the anchor where the card goes, before a flip.
        public PopupSide Side { get; set; } = PopupSide.Bottom;

        public double Gap { get; set; } = 8;

        public double Margin { get; set; } = 8;

        // The point on the anchor that the card and its tip follow, in the coordinates of the window. See PlacementRequest.Along.
        public double? Along { get; set; }

        // The distance from the start of the card to the point that lines up with Along. See PlacementRequest.AlignOffset.
        public double? AlignOffset { get; set; }

        // The room around the card inside the popup. A tooltip uses the shadow room of the popup frame.
        public Thickness Shadow { get; set; } = PopupFrame.ShadowMargin;

        // The anchor, in the coordinates of the window. When it is null, the anchor is the control of the tooltip.
        public Rect? Anchor { get; set; }

        // The room that the card may use, in the coordinates of the window. When it is null, it is the working area of the screen
        // of the control.
        public Rect? Bounds { get; set; }

        // The last result. It is null before the tooltip is placed.
        public PlacementResult? Last { get; private set; }

        // Raised each time the tooltip is placed, so the card can move its tip.
        public event Action<PlacementResult>? Placed;

        // Makes a tooltip of a control use a new rule.
        public static ToolTipAnchoring Use(Control control) => UseWith(control, new ToolTipAnchoring());

        // Makes a tooltip of a control use this rule.
        public static ToolTipAnchoring UseWith(Control control, ToolTipAnchoring anchoring)
        {
            ToolTip.SetPlacement(control, PlacementMode.Custom);
            ToolTip.SetCustomPopupPlacementCallback(control, anchoring.Place);
            return anchoring;
        }

        private void Place(CustomPopupPlacement placement)
        {
            if (placement.Target is not Visual target)
                return;

            var anchor = Anchor ?? PopupAnchoring.RectOf(target);
            var bounds = Bounds ?? PopupAnchoring.WorkingAreaOf(target);
            var card = new Size(
                Math.Max(0, placement.PopupSize.Width - Shadow.Left - Shadow.Right),
                Math.Max(0, placement.PopupSize.Height - Shadow.Top - Shadow.Bottom));

            var result = PopupPlacement.Place(new PlacementRequest(anchor, card, bounds, Side, Gap, Margin, Along, AlignOffset));
            PopupAnchoring.PutAt(placement, result, Shadow);
            Last = result;
            Placed?.Invoke(result);
        }
    }
}
