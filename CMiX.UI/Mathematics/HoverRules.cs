// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Media;

namespace CMiX.UI.Mathematics
{
    // The hover of Blender (widget_active_color): more saturation and more lightness in HSL. The alpha stays.
    public static class HoverRules
    {
        private const double SaturationGain = 1.15;

        public static Color Fill(Color rest) => Lighten(rest, SaturationGain, 1.2);

        public static Color Outline(Color rest) => Lighten(rest, SaturationGain, 1.15);

        public static Color Text(Color rest) => Lighten(rest, SaturationGain, 1.25);

        // A press is one step darker than the rest color.
        public static Color Pressed(Color rest) => Lighten(rest, SaturationGain, 0.85);

        private static Color Lighten(Color rest, double saturation, double lightness)
        {
            var hsl = rest.ToHsl();
            var result = new HslColor(
                hsl.A,
                hsl.H,
                Math.Clamp(hsl.S * saturation, 0, 1),
                Math.Clamp(hsl.L * lightness, 0, 1)).ToRgb();
            return Color.FromArgb(rest.A, result.R, result.G, result.B);
        }
    }
}
