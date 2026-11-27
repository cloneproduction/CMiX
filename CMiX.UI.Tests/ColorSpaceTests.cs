// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ColorSpaceTests
    {
        [Fact]
        public void HslToRgb_Hue360_IsRed()
        {
            var rgb = ColorSpace.HslToRgb(new Hsl(360, 1, 0.5));

            AssertRed(rgb);
        }

        [Fact]
        public void HslToRgb_Hue0_IsRed()
        {
            var rgb = ColorSpace.HslToRgb(new Hsl(0, 1, 0.5));

            AssertRed(rgb);
        }

        [Fact]
        public void HsvToRgb_Hue360_IsRed()
        {
            var rgb = ColorSpace.HsvToRgb(new Hsv(360, 1, 1));

            AssertRed(rgb);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(60)]
        [InlineData(120)]
        [InlineData(180)]
        [InlineData(240)]
        [InlineData(300)]
        public void RgbToHsv_HsvToRgbOfAHue_GivesTheHueBack(double hue)
        {
            var hsv = ColorSpace.RgbToHsv(ColorSpace.HsvToRgb(new Hsv(hue, 1, 1)));

            Assert.NotNull(hsv.H);
            Assert.Equal(hue, hsv.H.Value, 6);
        }

        // RgbToHsl computes a third with a float literal, so the hue is exact to 4 places only.
        [Theory]
        [InlineData(0)]
        [InlineData(60)]
        [InlineData(120)]
        [InlineData(180)]
        [InlineData(240)]
        [InlineData(300)]
        public void RgbToHsl_HslToRgbOfAHue_GivesTheHueBack(double hue)
        {
            var hsl = ColorSpace.RgbToHsl(ColorSpace.HslToRgb(new Hsl(hue, 1, 0.5)));

            Assert.NotNull(hsl.H);
            Assert.Equal(hue, hsl.H.Value, 4);
        }

        [Fact]
        public void RgbToHsv_Grey_HasNoHueAndZeroSaturation()
        {
            var hsv = ColorSpace.RgbToHsv(new Rgb(0.5, 0.5, 0.5));

            Assert.Null(hsv.H);
            Assert.Equal(0, hsv.S);
            Assert.Equal(0.5, hsv.V, 6);
        }

        [Fact]
        public void RgbToHsl_Grey_HasNoHue()
        {
            var hsl = ColorSpace.RgbToHsl(new Rgb(0.5, 0.5, 0.5));

            Assert.Null(hsl.H);
            Assert.Equal(0.5, hsl.L, 6);
        }

        private static void AssertRed(Rgb rgb)
        {
            Assert.Equal(1, rgb.R, 6);
            Assert.Equal(0, rgb.G, 6);
            Assert.Equal(0, rgb.B, 6);
        }
    }
}
