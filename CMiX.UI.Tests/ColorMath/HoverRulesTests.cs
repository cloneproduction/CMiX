// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using Xunit;

namespace CMiX.UI.Tests.ColorMath
{
    public class HoverRulesTests
    {
        [Fact]
        public void Fill_OfADarkGray_LightensBy20Percent()
        {
            AssertClose(Color.Parse("#262626"), HoverRules.Fill(Color.Parse("#202020")));
        }

        [Fact]
        public void Outline_OfAGray_LightensBy15Percent()
        {
            AssertClose(Color.Parse("#3D3D3D"), HoverRules.Outline(Color.Parse("#353535")));
        }

        [Fact]
        public void Text_OfALightGray_ReachesWhite()
        {
            AssertClose(Color.Parse("#FFFFFF"), HoverRules.Text(Color.Parse("#CCCCCC")));
        }

        [Fact]
        public void Fill_OfWhite_StaysWhite()
        {
            Assert.Equal(Colors.White, HoverRules.Fill(Colors.White));
        }

        [Fact]
        public void Pressed_OfAGray_DarkensBy15Percent()
        {
            AssertClose(Color.Parse("#292929"), HoverRules.Pressed(Color.Parse("#303030")));
        }

        [Fact]
        public void Fill_OfAColorWithAlpha_KeepsTheAlpha()
        {
            Assert.Equal(0x80, HoverRules.Fill(Color.Parse("#80202020")).A);
        }

        [Fact]
        public void Fill_OfTheAccent_GrowsTheSaturation()
        {
            var rest = Color.Parse("#5680C2");

            var hover = HoverRules.Fill(rest);

            Assert.True(hover.ToHsl().S > rest.ToHsl().S);
        }

        private static void AssertClose(Color expected, Color actual)
        {
            Assert.Equal(expected.A, actual.A);
            Assert.InRange(Math.Abs(expected.R - actual.R), 0, 1);
            Assert.InRange(Math.Abs(expected.G - actual.G), 0, 1);
            Assert.InRange(Math.Abs(expected.B - actual.B), 0, 1);
        }
    }
}
