// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups
{
    // The frame of every popup and menu: an outlined rounded panel with padding, in a room of ShadowMargin.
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
                if (application != null && application.TryGetResource("ShadowMargin", application.ActualThemeVariant, out var value) && value is Thickness margin)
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

        protected override Type StyleKeyOverride => typeof(PopupFrame);
    }
}
