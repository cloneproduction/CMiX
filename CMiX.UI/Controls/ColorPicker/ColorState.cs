// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.ColorMath;

namespace CMiX.UI.Controls.ColorPicker
{
    public record struct ColorState
    {
        double red;
        double green;
        double blue;

        double hue;

        double hsvSaturation;
        double hsvValue;

        double hslSaturation;
        double hslLightness;

        public ColorState(double r, double g, double b, double a, double h, double hsvS, double v, double hslS, double l)
        {
            red = r;
            green = g;
            blue = b;
            Alpha = a;
            hue = h;
            hsvSaturation = hsvS;
            hsvValue = v;
            hslSaturation = hslS;
            hslLightness = l;
        }

        public double Alpha { get; set; }

        public double Red
        {
            get => red;
            set
            {
                red = value;
                FromRgb();
            }
        }

        public double Green
        {
            get => green;
            set
            {
                green = value;
                FromRgb();
            }
        }

        public double Blue
        {
            get => blue;
            set
            {
                blue = value;
                FromRgb();
            }
        }

        public double HsvHue
        {
            get => hue;
            set
            {
                hue = value;
                FromHsv();
            }
        }

        public double HsvSaturation
        {
            get => hsvSaturation;
            set
            {
                hsvSaturation = value;
                FromHsv();
            }
        }

        public double HsvValue
        {
            get => hsvValue;
            set
            {
                hsvValue = value;
                FromHsv();
            }
        }
        public double HslHue
        {
            get => hue;
            set
            {
                hue = value;
                FromHsl();
            }
        }

        public double HslSaturation
        {
            get => hslSaturation;
            set
            {
                hslSaturation = value;
                FromHsl();
            }
        }

        public double HslLightness
        {
            get => hslLightness;
            set
            {
                hslLightness = value;
                FromHsl();
            }
        }

        private void FromRgb()
        {
            var rgb = new Rgb(red, green, blue);
            var hsv = ColorSpace.RgbToHsv(rgb);
            hue = hsv.H ?? hue;
            hsvSaturation = hsv.S ?? hsvSaturation;
            hsvValue = hsv.V;
            var hsl = ColorSpace.RgbToHsl(rgb);
            hslSaturation = hsl.S ?? hslSaturation;
            hslLightness = hsl.L;
        }

        private void FromHsv()
        {
            var hsv = new Hsv(hue, hsvSaturation, hsvValue);
            var rgb = ColorSpace.HsvToRgb(hsv);
            red = rgb.R;
            green = rgb.G;
            blue = rgb.B;
            var hsl = ColorSpace.HsvToHsl(hsv);
            hslSaturation = hsl.S ?? hslSaturation;
            hslLightness = hsl.L;
        }

        private void FromHsl()
        {
            var hsl = new Hsl(hue, hslSaturation, hslLightness);
            var rgb = ColorSpace.HslToRgb(hsl);
            red = rgb.R;
            green = rgb.G;
            blue = rgb.B;
            var hsv = ColorSpace.HslToHsv(hsl);
            hsvSaturation = hsv.S ?? hsvSaturation;
            hsvValue = hsv.V;
        }
    }
}
