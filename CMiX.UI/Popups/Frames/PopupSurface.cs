// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups.Frames;

// Draws a popup: the room for the tip, the fill, the outline, the corners and the title row.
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
    public static readonly StyledProperty<double> PanelMinWidthProperty =
        AvaloniaProperty.Register<PopupSurface, double>(nameof(PanelMinWidth));

    public double PanelMinWidth
    {
        get => GetValue(PanelMinWidthProperty);
        set => SetValue(PanelMinWidthProperty, value);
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

    // The fill and the outline, without the room around them.
    public Control? Card { get; private set; }

    // The card of the first surface in the content of a popup. Null when the content has no surface.
    public static Control? CardOf(Control content) =>
        content.GetSelfAndVisualDescendants().OfType<PopupSurface>().FirstOrDefault()?.Card;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        Card = e.NameScope.Find<Control>("PART_Surface");
    }

    // The theme fades the surface in when :shown starts: on each open of the popup.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        PseudoClasses.Set(":shown", true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        PseudoClasses.Set(":shown", false);
    }
}
