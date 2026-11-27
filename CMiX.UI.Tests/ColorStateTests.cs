// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ColorStateTests
    {
        [Fact]
        public void RGB_R_OnAGrey_KeepsTheHueAndUpdatesTheValue()
        {
            var state = new ColorState(0.5, 0.5, 0.5, 1, 120, 0, 0.2, 120, 0, 0.2);

            state.RGB_R = 0.5;

            Assert.Equal(120, state.HSV_H, 6);
            Assert.Equal(120, state.HSL_H, 6);
            Assert.Equal(0.5, state.HSV_V, 6);
            Assert.Equal(0.5, state.HSL_L, 6);
        }

        [Fact]
        public void HSV_H_SetToGreen_UpdatesRgb()
        {
            var state = new ColorState(1, 0, 0, 1, 0, 1, 1, 0, 1, 0.5);

            state.HSV_H = 120;

            Assert.Equal(0, state.RGB_R, 6);
            Assert.Equal(1, state.RGB_G, 6);
            Assert.Equal(0, state.RGB_B, 6);
            Assert.Equal(120, state.HSL_H, 6);
        }

        [Fact]
        public void Constructor_TenValues_StoresEveryValue()
        {
            var state = new ColorState(0.1, 0.2, 0.3, 0.4, 50, 0.6, 0.7, 80, 0.9, 0.35);

            Assert.Equal(0.1, state.RGB_R);
            Assert.Equal(0.2, state.RGB_G);
            Assert.Equal(0.3, state.RGB_B);
            Assert.Equal(0.4, state.A);
            Assert.Equal(50, state.HSV_H);
            Assert.Equal(0.6, state.HSV_S);
            Assert.Equal(0.7, state.HSV_V);
            Assert.Equal(80, state.HSL_H);
            Assert.Equal(0.9, state.HSL_S);
            Assert.Equal(0.35, state.HSL_L);
        }
    }
}
