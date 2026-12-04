// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.ColorMath;

namespace CMiX.UI.Controls.ColorPicker
{
    public record struct ColorState
    {
        double _RGB_R;
        double _RGB_G;
        double _RGB_B;

        double _H;

        double _HSV_S;
        double _HSV_V;

        double _HSL_S;
        double _HSL_L;

        public ColorState(double r, double g, double b, double a, double h, double hsvS, double v, double hslS, double l)
        {
            _RGB_R = r;
            _RGB_G = g;
            _RGB_B = b;
            A = a;
            _H = h;
            _HSV_S = hsvS;
            _HSV_V = v;
            _HSL_S = hslS;
            _HSL_L = l;
        }

        public double A { get; set; }

        public double RGB_R
        {
            get => _RGB_R;
            set
            {
                _RGB_R = value;
                FromRgb();
            }
        }

        public double RGB_G
        {
            get => _RGB_G;
            set
            {
                _RGB_G = value;
                FromRgb();
            }
        }

        public double RGB_B
        {
            get => _RGB_B;
            set
            {
                _RGB_B = value;
                FromRgb();
            }
        }

        public double HSV_H
        {
            get => _H;
            set
            {
                _H = value;
                FromHsv();
            }
        }

        public double HSV_S
        {
            get => _HSV_S;
            set
            {
                _HSV_S = value;
                FromHsv();
            }
        }

        public double HSV_V
        {
            get => _HSV_V;
            set
            {
                _HSV_V = value;
                FromHsv();
            }
        }
        public double HSL_H
        {
            get => _H;
            set
            {
                _H = value;
                FromHsl();
            }
        }

        public double HSL_S
        {
            get => _HSL_S;
            set
            {
                _HSL_S = value;
                FromHsl();
            }
        }

        public double HSL_L
        {
            get => _HSL_L;
            set
            {
                _HSL_L = value;
                FromHsl();
            }
        }

        private void FromRgb()
        {
            var rgb = new Rgb(_RGB_R, _RGB_G, _RGB_B);
            var hsv = ColorSpace.RgbToHsv(rgb);
            _H = hsv.H ?? _H;
            _HSV_S = hsv.S ?? _HSV_S;
            _HSV_V = hsv.V;
            var hsl = ColorSpace.RgbToHsl(rgb);
            _HSL_S = hsl.S ?? _HSL_S;
            _HSL_L = hsl.L;
        }

        private void FromHsv()
        {
            var hsv = new Hsv(_H, _HSV_S, _HSV_V);
            var rgb = ColorSpace.HsvToRgb(hsv);
            _RGB_R = rgb.R;
            _RGB_G = rgb.G;
            _RGB_B = rgb.B;
            var hsl = ColorSpace.HsvToHsl(hsv);
            _HSL_S = hsl.S ?? _HSL_S;
            _HSL_L = hsl.L;
        }

        private void FromHsl()
        {
            var hsl = new Hsl(_H, _HSL_S, _HSL_L);
            var rgb = ColorSpace.HslToRgb(hsl);
            _RGB_R = rgb.R;
            _RGB_G = rgb.G;
            _RGB_B = rgb.B;
            var hsv = ColorSpace.HslToHsv(hsl);
            _HSV_S = hsv.S ?? _HSV_S;
            _HSV_V = hsv.V;
        }
    }
}
