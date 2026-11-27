// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ColorSpaceHelperTests
    {
        [Fact]
        public void HslToRgb_Hue360_IsRed()
        {
            var rgb = ColorSpaceHelper.HslToRgb(360, 1, 0.5);

            AssertRed(rgb.Item1, rgb.Item2, rgb.Item3);
        }

        [Fact]
        public void HslToRgb_Hue0_IsRed()
        {
            var rgb = ColorSpaceHelper.HslToRgb(0, 1, 0.5);

            AssertRed(rgb.Item1, rgb.Item2, rgb.Item3);
        }

        [Fact]
        public void HsvToRgb_Hue360_IsRed()
        {
            var rgb = ColorSpaceHelper.HsvToRgb(360, 1, 1);

            AssertRed(rgb.Item1, rgb.Item2, rgb.Item3);
        }

        private static void AssertRed(double r, double g, double b)
        {
            Assert.Equal(1, r, 6);
            Assert.Equal(0, g, 6);
            Assert.Equal(0, b, 6);
        }
    }
}
