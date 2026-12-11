// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker
{
    public class ColorStateTests
    {
        [Fact]
        public void SetRed_OnAGrey_KeepsTheHueAndUpdatesTheValue()
        {
            var state = new ColorState(0.5, 0.5, 0.5, 1, 120, 0, 0.2, 0, 0.2);

            state.Red = 0.5;

            Assert.Equal(120, state.HsvHue, 6);
            Assert.Equal(120, state.HslHue, 6);
            Assert.Equal(0.5, state.HsvValue, 6);
            Assert.Equal(0.5, state.HslLightness, 6);
        }

        [Fact]
        public void SetHue_Green_UpdatesRgb()
        {
            var state = new ColorState(1, 0, 0, 1, 0, 1, 1, 1, 0.5);

            state.HsvHue = 120;

            Assert.Equal(0, state.Red, 6);
            Assert.Equal(1, state.Green, 6);
            Assert.Equal(0, state.Blue, 6);
            Assert.Equal(120, state.HslHue, 6);
        }

        [Fact]
        public void Constructor_NineValues_StoresEveryValue()
        {
            var state = new ColorState(0.1, 0.2, 0.3, 0.4, 50, 0.6, 0.7, 0.9, 0.35);

            Assert.Equal(0.1, state.Red);
            Assert.Equal(0.2, state.Green);
            Assert.Equal(0.3, state.Blue);
            Assert.Equal(0.4, state.Alpha);
            Assert.Equal(50, state.HsvHue);
            Assert.Equal(0.6, state.HsvSaturation);
            Assert.Equal(0.7, state.HsvValue);
            Assert.Equal(50, state.HslHue);
            Assert.Equal(0.9, state.HslSaturation);
            Assert.Equal(0.35, state.HslLightness);
        }
    }
}
