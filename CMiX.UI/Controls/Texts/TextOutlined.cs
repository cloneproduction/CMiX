// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace CMiX.UI.Controls.Texts;

// A short text with an outline: it draws the outline of the glyphs with a pen, then fills them.
public class TextOutlined : Control
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<TextOutlined, string?>(nameof(Text));

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner<TextOutlined>();

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public static readonly StyledProperty<double> FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner<TextOutlined>();

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner<TextOutlined>();

    public FontWeight FontWeight
    {
        get => GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<TextOutlined>();

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public static readonly StyledProperty<IBrush?> OutlineBrushProperty =
        AvaloniaProperty.Register<TextOutlined, IBrush?>(nameof(OutlineBrush));

    public IBrush? OutlineBrush
    {
        get => GetValue(OutlineBrushProperty);
        set => SetValue(OutlineBrushProperty, value);
    }

    public static readonly StyledProperty<double> OutlineThicknessProperty =
        AvaloniaProperty.Register<TextOutlined, double>(nameof(OutlineThickness));

    public double OutlineThickness
    {
        get => GetValue(OutlineThicknessProperty);
        set => SetValue(OutlineThicknessProperty, value);
    }

    private static readonly AvaloniaProperty[] MeasureProperties =
        [TextProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty, OutlineThicknessProperty];

    private FormattedText? formatted;
    private Geometry? glyphs;
    private Pen? outline;
    private Geometry? shape;

    static TextOutlined()
    {
        AffectsMeasure<TextOutlined>(MeasureProperties);
        AffectsRender<TextOutlined>(ForegroundProperty, OutlineBrushProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (Array.IndexOf(MeasureProperties, change.Property) >= 0)
        {
            formatted = null;
            glyphs = null;
            shape = null;
        }

        if (change.Property == OutlineBrushProperty || change.Property == OutlineThicknessProperty)
        {
            outline = null;
            shape = null;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var text = Formatted();
        return new Size(text.WidthIncludingTrailingWhitespace + OutlineThickness, text.Height + OutlineThickness);
    }

    public override void Render(DrawingContext context)
    {
        glyphs ??= Formatted().BuildGeometry(new Point(OutlineThickness / 2, OutlineThickness / 2));
        if (glyphs is null)
            return;

        DrawShadow(context, glyphs);
        if (OutlineBrush is not null && OutlineThickness > 0)
        {
            outline ??= new Pen(OutlineBrush, OutlineThickness, lineJoin: PenLineJoin.Round);
            context.DrawGeometry(null, outline, glyphs);
        }
        context.DrawGeometry(Foreground, null, glyphs);
    }

    // One shape for the letters and their outline: two shapes make the shadow darker where they overlap.
    private void DrawShadow(DrawingContext context, Geometry letters)
    {
        if (TextShadow.GetBrush(this) is not { } shadow || (OutlineBrush ?? Foreground) is not { } ink)
            return;

        shape ??= ShapeOf(letters);
        using (context.PushTransform(TextShadow.OffsetOf(this)))
            context.DrawGeometry(TextShadow.Of(shadow, ink), null, shape);
    }

    private Geometry ShapeOf(Geometry letters)
    {
        if (OutlineBrush is null || OutlineThickness <= 0)
            return letters;

        var widened = letters.GetWidenedGeometry(new Pen(Brushes.Black, OutlineThickness, lineJoin: PenLineJoin.Round));
        return new CombinedGeometry(GeometryCombineMode.Union, letters, widened);
    }

    // The brush only makes the geometry: a null brush gives no geometry.
    private FormattedText Formatted() =>
        formatted ??= new FormattedText(Text ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily, FontStyle.Normal, FontWeight), FontSize, Brushes.Black);
}
