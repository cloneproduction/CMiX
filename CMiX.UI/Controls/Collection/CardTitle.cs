// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Collection;

// Draws the band and the title of a card that is not in the window, where the card has its header and its title.
public sealed class CardTitle
{
    public static readonly AttachedProperty<string?> TextProperty = AvaloniaProperty.RegisterAttached<CardTitle, ContentControlNearView, string?>("Text");

    static CardTitle() => TextProperty.Changed.AddClassHandler<ContentControlNearView>((place, _) => place.InvalidateVisual());

    public static string? GetText(ContentControlNearView place) => place.GetValue(TextProperty);

    public static void SetText(ContentControlNearView place, string? text) => place.SetValue(TextProperty, text);

    // The Background of the place is the background of its card. Null is the background of the theme, as on the card.
    internal static void Draw(ContentControlNearView place, DrawingContext context)
    {
        if (GetText(place) is not { Length: > 0 } text)
            return;

        var height = ThemeResource.Get(place, "ControlHeightMD", 0d);
        var band = new Rect(0, 0, place.Bounds.Width, Math.Min(height, place.Bounds.Height));
        context.DrawRectangle(place.Background ?? ThemeResource.Find<IBrush>(place, "EntryRestBandBrush"), null, band);

        var title = new FormattedText(text, CultureInfo.CurrentCulture, place.FlowDirection,
            new Typeface(place.FontFamily, place.FontStyle, place.FontWeight, place.FontStretch),
            ThemeResource.Get(place, "FontSizeMD", place.FontSize), ThemeResource.Find<IBrush>(place, "TextMutedBrush")) { MaxLineCount = 1 };
        var padding = ThemeResource.Get(place, "PaddingContent", default(Thickness));
        var textPadding = ThemeResource.Get(place, "PaddingText", default(Thickness));
        // The box of the chevron and the icon of the kind are before the title.
        var partsBefore = 2 * (ThemeResource.Get(place, "IconSize", 0d) + ThemeResource.Get(place, "SpacingContent", 0d));
        var left = padding.Left + partsBefore + textPadding.Left;
        var top = textPadding.Top + (height - title.Height - textPadding.Top - textPadding.Bottom) / 2;
        // A title that is too long is cut with no ellipsis, as on the card.
        using (context.PushRenderOptions(TextBlockShadowed.GreyEdges))
        using (context.PushClip(new Rect(left, 0, Math.Max(0, band.Width - left - padding.Right), band.Height)))
            context.DrawText(title, new Point(left, top));
    }
}
