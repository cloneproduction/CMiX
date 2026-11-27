// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    public struct ColorState
    {
        double _RGB_R;
        double _RGB_G;
        double _RGB_B;

        double _A;

        double _HSV_H;
        double _HSV_S;
        double _HSV_V;

        double _HSL_H;
        double _HSL_S;
        double _HSL_L;

        public ColorState(double rGB_R, double rGB_G, double rGB_B, double a, double hSV_H, double hSV_S, double hSV_V, double hSL_h, double hSL_s, double hSL_l)
        {
            _RGB_R = rGB_R;
            _RGB_G = rGB_G;
            _RGB_B = rGB_B;
            _A = a;
            _HSV_H = hSV_H;
            _HSV_S = hSV_S;
            _HSV_V = hSV_V;
            _HSL_H = hSL_h;
            _HSL_S = hSL_s;
            _HSL_L = hSL_l;
        }

        public double A
        {
            get => _A;
            set
            {
                _A = value;
            }
        }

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
            get => _HSV_H;
            set
            {
                _HSV_H = value;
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
            get => _HSL_H;
            set
            {
                _HSL_H = value;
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
            _HSV_H = hsv.H ?? _HSV_H;
            _HSV_S = hsv.S ?? _HSV_S;
            _HSV_V = hsv.V;
            var hsl = ColorSpace.RgbToHsl(rgb);
            _HSL_H = hsl.H ?? _HSL_H;
            _HSL_S = hsl.S ?? _HSL_S;
            _HSL_L = hsl.L;
        }

        private void FromHsv()
        {
            var hsv = new Hsv(_HSV_H, _HSV_S, _HSV_V);
            var rgb = ColorSpace.HsvToRgb(hsv);
            _RGB_R = rgb.R;
            _RGB_G = rgb.G;
            _RGB_B = rgb.B;
            var hsl = ColorSpace.HsvToHsl(hsv);
            _HSL_H = hsl.H ?? _HSL_H;
            _HSL_S = hsl.S ?? _HSL_S;
            _HSL_L = hsl.L;
        }

        private void FromHsl()
        {
            var hsl = new Hsl(_HSL_H, _HSL_S, _HSL_L);
            var rgb = ColorSpace.HslToRgb(hsl);
            _RGB_R = rgb.R;
            _RGB_G = rgb.G;
            _RGB_B = rgb.B;
            var hsv = ColorSpace.HslToHsv(hsl);
            _HSV_H = hsv.H ?? _HSV_H;
            _HSV_S = hsv.S ?? _HSV_S;
            _HSV_V = hsv.V;
        }
    }
}
