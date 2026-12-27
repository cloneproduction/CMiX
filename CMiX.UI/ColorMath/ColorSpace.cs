// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.ColorMath;

// H is null when the colour has no hue. S is null for black.
internal static class ColorSpace
{
    public static Hsv RgbToHsv(Rgb rgb)
    {
        double min = Math.Min(rgb.R, Math.Min(rgb.G, rgb.B)), max = Math.Max(rgb.R, Math.Max(rgb.G, rgb.B));
        if (max == 0)
            return new Hsv(null, null, 0);

        double delta = max - min;
        return new Hsv(Hue(rgb, max, delta), delta / max, max);
    }

    // A null H or S counts as 0.
    public static Rgb HsvToRgb(Hsv hsv)
    {
        double h = NormalizeHue(hsv.H ?? 0), s = hsv.S ?? 0, v = hsv.V;
        if (s == 0)
            return new Rgb(v, v, v);

        h /= 60;
        int i = (int)h;
        double f = h - i;
        double p = (v * (1 - s));
        double q = (v * (1 - s * f));
        double t = (v * (1 - s * (1 - f)));

        switch (i)
        {
            case 0: return new Rgb(v, t, p);
            case 1: return new Rgb(q, v, p);
            case 2: return new Rgb(p, v, t);
            case 3: return new Rgb(p, q, v);
            case 4: return new Rgb(t, p, v);
            default: return new Rgb(v, p, q);
        }
    }

    // The hexcone hue in degrees 0 to 360.
    private static double? Hue(Rgb rgb, double max, double delta)
    {
        if (delta == 0)
            return null;

        double h;
        if (rgb.R == max)
            h = (rgb.G - rgb.B) / delta;
        else if (rgb.G == max)
            h = 2 + (rgb.B - rgb.R) / delta;
        else
            h = 4 + (rgb.R - rgb.G) / delta;

        return NormalizeHue(h * 60);
    }

    private static double NormalizeHue(double h) => ((h % 360) + 360) % 360;
}
