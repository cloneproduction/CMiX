// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Frames
{
    // Holds a menu or a popup of entries: the popup padding, a Tab loop, and a tip that PopupAnchoring places.
    public class PopupFrame : ContentControl
    {
        // The room around the visible panel, for the tip of a card. The popup is this much larger than the panel on every side.
        // A popup that is placed by hand adds it to its offsets to place the panel, not the popup.
        // The value is the token ShadowMargin of Geometry.axaml.
        public static Thickness ShadowMargin
        {
            get
            {
                var application = Application.Current;
                if (application is not null && application.TryGetResource("ShadowMargin", application.ActualThemeVariant, out var value) && value is Thickness margin)
                    return margin;
                return default;
            }
        }

        // The least width of the visible panel, without the margin of the shadow.
        public static readonly StyledProperty<double> PanelMinWidthProperty =
            AvaloniaProperty.Register<PopupFrame, double>(nameof(PanelMinWidth));
        public double PanelMinWidth
        {
            get => GetValue(PanelMinWidthProperty);
            set => SetValue(PanelMinWidthProperty, value);
        }

        private PopupTip? tip;
        private PlacementResult? tipPlace;

        protected override Type StyleKeyOverride => typeof(PopupFrame);

        // Shows the tip on the edge and at the offset that the placement gives. PopupAnchoring calls it when PopupTip.Shows is set.
        public void Place(PlacementResult result)
        {
            tipPlace = result;
            UpdateTip();
        }

        public void HideTip()
        {
            tipPlace = null;
            if (tip is not null)
                tip.IsVisible = false;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            tip = e.NameScope.Find<PopupTip>("PART_Tip");
            UpdateTip();
        }

        private void UpdateTip()
        {
            if (tip is null || tipPlace is not { } result)
                return;

            tip.Place(result.TipEdge, result.TipOffset);
            tip.IsVisible = true;
        }
    }
}
