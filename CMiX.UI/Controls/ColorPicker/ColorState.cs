// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.ColorMath;

namespace CMiX.UI.Controls.ColorPicker;

public record struct ColorState
{
    double red;
    double green;
    double blue;

    double hue;

    double hsvSaturation;
    double hsvValue;

    public ColorState(double r, double g, double b, double a, double h, double hsvS, double v)
    {
        red = r;
        green = g;
        blue = b;
        Alpha = a;
        hue = h;
        hsvSaturation = hsvS;
        hsvValue = v;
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

    private void FromRgb()
    {
        var rgb = new Rgb(red, green, blue);
        var hsv = ColorSpace.RgbToHsv(rgb);
        hue = hsv.H ?? hue;
        hsvSaturation = hsv.S ?? hsvSaturation;
        hsvValue = hsv.V;
    }

    private void FromHsv()
    {
        var hsv = new Hsv(hue, hsvSaturation, hsvValue);
        var rgb = ColorSpace.HsvToRgb(hsv);
        red = rgb.R;
        green = rgb.G;
        blue = rgb.B;
    }
}
