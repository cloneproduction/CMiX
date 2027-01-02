// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace CMiX.UI.Controls.Texts;

// A TextBlock that draws its shadow under its letters.
public class TextBlockShadowed : TextBlock
{
    internal static readonly RenderOptions GreyEdges = new() { TextRenderingMode = TextRenderingMode.Antialias };

    // The clip of the control cuts the shadow under the lowest letters. So the control clips the letters and the shadow itself.
    static TextBlockShadowed() => ClipToBoundsProperty.OverrideDefaultValue<TextBlockShadowed>(false);

    public TextBlockShadowed() => PseudoClasses.Add(TextShadow.DrawnClass);

    // The styles of the TextBlock apply to this control as well.
    protected override Type StyleKeyOverride => typeof(TextBlock);

    protected override void RenderTextLayout(DrawingContext context, Point origin)
    {
        var bounds = new Rect(Bounds.Size);

        // The layer of the effect draws grey edges, so the letters keep them.
        using (context.PushRenderOptions(GreyEdges))
        {
            if (TextShadow.GetBrush(this) is { } shadow)
            {
                using (context.PushTransform(TextShadow.OffsetOf(this)))
                using (context.PushClip(bounds))
                    TextShadow.Draw(context, TextLayout, origin, shadow);
            }

            using (context.PushClip(bounds))
                base.RenderTextLayout(context, origin);
        }
    }
}
