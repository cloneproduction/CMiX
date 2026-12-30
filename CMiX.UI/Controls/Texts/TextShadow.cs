// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;

namespace CMiX.UI.Controls.Texts;

// Draws the shadow of a text or an icon as a second copy, one pixel lower. It needs no effect, so no layer of the graphics card.
public static class TextShadow
{
    // The control has this pseudo class when it draws its shadow itself. Every other text keeps the effect.
    internal const string DrawnClass = ":drawnshadow";

    public static readonly AttachedProperty<ISolidColorBrush?> BrushProperty =
        AvaloniaProperty.RegisterAttached<Visual, ISolidColorBrush?>("Brush", typeof(TextShadow));

    static TextShadow() => BrushProperty.Changed.AddClassHandler<Visual>((visual, _) => visual.InvalidateVisual());

    public static ISolidColorBrush? GetBrush(Visual visual) => visual.GetValue(BrushProperty);

    public static void SetBrush(Visual visual, ISolidColorBrush? value) => visual.SetValue(BrushProperty, value);

    // One pixel of the screen, as the effect has at every scale.
    // It points down on the screen, also when the control is turned.
    internal static Matrix OffsetOf(Visual visual)
    {
        if (TopLevel.GetTopLevel(visual) is not { } window)
            return Matrix.CreateTranslation(0, 1);

        var pixel = 1 / window.RenderScaling;
        if (visual.TransformToVisual(window) is not { } toWindow || !toWindow.TryInvert(out var toVisual))
            return Matrix.CreateTranslation(0, pixel);

        return Matrix.CreateTranslation(pixel * toVisual.M21, pixel * toVisual.M22);
    }

    // The shadow of a transparent ink is as transparent as the ink.
    internal static IBrush Of(ISolidColorBrush shadow, IBrush ink)
    {
        var alpha = ink is ISolidColorBrush solid ? solid.Color.A / 255.0 * solid.Opacity : ink.Opacity;
        return new ImmutableSolidColorBrush(shadow.Color, shadow.Opacity * alpha);
    }

    internal static void Draw(DrawingContext context, TextLayout layout, Point origin, ISolidColorBrush shadow)
    {
        var y = origin.Y;
        foreach (var line in layout.TextLines)
        {
            var x = origin.X + line.Start;
            foreach (var run in line.TextRuns)
            {
                if (run is not DrawableTextRun drawable)
                    continue;

                if (run is ShapedTextRun { Properties.ForegroundBrush: { } ink } shaped && shaped.GlyphRun.GlyphInfos.Count > 0)
                {
                    using (context.PushTransform(Matrix.CreateTranslation(x, y + line.Baseline - shaped.Baseline)))
                        context.DrawGlyphRun(Of(shadow, ink), shaped.GlyphRun);
                }

                x += drawable.Size.Width;
            }

            y += line.Height;
        }
    }
}
