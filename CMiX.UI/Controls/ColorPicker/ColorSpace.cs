// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

// Conversions between the color spaces of the color picker.

using System;

namespace CMiX.UI.Controls.ColorPicker
{
    public static class ColorSpace
    {
        /// <summary>Converts RGB to HSV. H and S are null for a grey or black.</summary>
        public static Hsv RgbToHsv(Rgb rgb)
        {
            double r = rgb.R, g = rgb.G, b = rgb.B;
            double min, max, delta;
            double h, s, v;

            min = Math.Min(r, Math.Min(g, b));
            max = Math.Max(r, Math.Max(g, b));
            v = max;
            delta = max - min;
            if (max != 0)
                s = delta / max;
            else
            {
                //pure black
                return new Hsv(null, null, v);
            }
            if (r == max)
                h = (g - b) / delta;       // between yellow & magenta
            else if (g == max)
                h = 2 + (b - r) / delta;   // between cyan & yellow
            else
                h = 4 + (r - g) / delta;   // between magenta & cyan
            h *= 60;
            if (h < 0)
                h += 360;
            if (Double.IsNaN(h)) //delta == 0, case of pure gray
                return new Hsv(null, s, v);

            return new Hsv(h, s, v);
        }

        /// <summary>Converts RGB to HSL. H and S are null for a grey or black.</summary>
        public static Hsl RgbToHsl(Rgb rgb)
        {
            double r = rgb.R, g = rgb.G, b = rgb.B;
            double h, s, l;

            double min = Math.Min(Math.Min(r, g), b);
            double max = Math.Max(Math.Max(r, g), b);
            double delta = max - min;
            l = (max + min) / 2;

            if (max == 0)
            {
                //pure black
                return new Hsl(null, null, 0);
            }

            if (delta == 0)
            {
                //gray
                return new Hsl(null, 0, l);
            }

            //magic
            s = l <= 0.5 ? delta / (max + min) : delta / (2 - max - min);

            if (r == max)
                h = (g - b) / 6 / delta;
            else if (g == max)
                h = 1.0f / 3 + (b - r) / 6 / delta;
            else
                h = 2.0f / 3 + (r - g) / 6 / delta;

            if (h < 0)
                h += 1;
            if (h > 1)
                h -= 1;

            h *= 360;

            return new Hsl(h, s, l);
        }

        /// <summary>Converts HSV to RGB. A null H or S counts as 0.</summary>
        public static Rgb HsvToRgb(Hsv hsv)
        {
            double h = hsv.H ?? 0, s = hsv.S ?? 0, v = hsv.V;
            if (s == 0)
            {
                // achromatic (grey)
                return new Rgb(v, v, v);
            }
            if (h >= 360.0)
                h = 0;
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
            };
        }

        /// <summary>Converts HSV to HSL. H stays the same. S is null for black or white.</summary>
        public static Hsl HsvToHsl(Hsv hsv)
        {
            double s = hsv.S ?? 0, v = hsv.V;
            double hsl_l = v * (1 - s / 2);
            if (hsl_l == 0 || hsl_l == 1)
                return new Hsl(hsv.H, null, hsl_l);
            double hsl_s = (v - hsl_l) / Math.Min(hsl_l, 1 - hsl_l);
            return new Hsl(hsv.H, hsl_s, hsl_l);
        }

        /// <summary>Converts HSL to RGB. A null H or S counts as 0.</summary>
        public static Rgb HslToRgb(Hsl hsl)
        {
            double h = hsl.H ?? 0, s = hsl.S ?? 0, l = hsl.L;
            if (h >= 360.0)
                h = 0;
            int hueCircleSegment = (int)(h / 60);
            double circleSegmentFraction = (h - (60 * hueCircleSegment)) / 60;

            double maxRGB = l < 0.5 ? l * (1 + s) : l + s - l * s;
            double minRGB = 2 * l - maxRGB;
            double delta = maxRGB - minRGB;

            switch (hueCircleSegment)
            {
                case 0: return new Rgb(maxRGB, delta * circleSegmentFraction + minRGB, minRGB); //red-yellow
                case 1: return new Rgb(delta * (1 - circleSegmentFraction) + minRGB, maxRGB, minRGB); //yellow-green
                case 2: return new Rgb(minRGB, maxRGB, delta * circleSegmentFraction + minRGB); //green-cyan
                case 3: return new Rgb(minRGB, delta * (1 - circleSegmentFraction) + minRGB, maxRGB); //cyan-blue
                case 4: return new Rgb(delta * circleSegmentFraction + minRGB, minRGB, maxRGB); //blue-purple
                default: return new Rgb(maxRGB, minRGB, delta * (1 - circleSegmentFraction) + minRGB); //purple-red and invalid values
            }
        }

        /// <summary>Converts HSL to HSV. H stays the same. S is null for black.</summary>
        public static Hsv HslToHsv(Hsl hsl)
        {
            double s = hsl.S ?? 0, l = hsl.L;
            double hsv_v = l + s * Math.Min(l, 1 - l);
            if (hsv_v == 0)
                return new Hsv(hsl.H, null, hsv_v);
            double hsv_s = 2 * (1 - l / hsv_v);
            return new Hsv(hsl.H, hsv_s, hsv_v);
        }
    }
}
