// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Popups
{
    // The surface of every popup of CMiX: the room around the fill, the fill, its outline and the corners.
    // PopupFrame, PopupCard and DropdownFrame show it. Each of them keeps its own placement.
    // Padding is the room around the content. PositionedControl.Position gives the corners of the fill.
    public class PopupSurface : ContentControl
    {
        // The room around the fill: the tip of a card lies in it.
        public static readonly StyledProperty<Thickness> ShadowMarginProperty =
            AvaloniaProperty.Register<PopupSurface, Thickness>(nameof(ShadowMargin), PopupFrame.ShadowMargin);

        public Thickness ShadowMargin
        {
            get => GetValue(ShadowMarginProperty);
            set => SetValue(ShadowMarginProperty, value);
        }

        // The smallest width of the fill.
        public static readonly StyledProperty<double> SurfaceMinWidthProperty =
            AvaloniaProperty.Register<PopupSurface, double>(nameof(SurfaceMinWidth));

        public double SurfaceMinWidth
        {
            get => GetValue(SurfaceMinWidthProperty);
            set => SetValue(SurfaceMinWidthProperty, value);
        }

        // The text of the title row above the content. No text, no title row. See PopupTitle.
        public static readonly StyledProperty<string?> TitleProperty =
            AvaloniaProperty.Register<PopupSurface, string?>(nameof(Title));

        public string? Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        // A part that lies on the fill and has the shadow too: the tip of a card.
        public static readonly StyledProperty<object?> OverlayProperty =
            AvaloniaProperty.Register<PopupSurface, object?>(nameof(Overlay));

        public object? Overlay
        {
            get => GetValue(OverlayProperty);
            set => SetValue(OverlayProperty, value);
        }
    }
}
