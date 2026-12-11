using System;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using Xunit;

namespace CMiX.UI.Tests.ColorMath
{
    public class ColorMixTests
    {
        private static readonly Color Dark = Color.FromRgb(34, 34, 36);
        private static readonly Color Amber = Color.FromRgb(233, 211, 73);

        [Fact]
        public void Lerp_AtTheEnds_GivesTheTwoColors()
        {
            Assert.Equal(Dark, ColorMix.Lerp(Dark, Amber, 0));
            Assert.Equal(Amber, ColorMix.Lerp(Dark, Amber, 1));
        }

        [Fact]
        public void Lerp_InTheMiddle_GivesTheRoundedAverageOfEachChannel()
        {
            var middle = ColorMix.Lerp(Color.FromRgb(0, 10, 255), Color.FromRgb(255, 11, 0), 0.5);

            Assert.Equal(Color.FromRgb(128, 11, 128), middle);
        }

        [Fact]
        public void Lerp_WithAnAmountOutsideZeroAndOne_StopsAtTheEnds()
        {
            Assert.Equal(Dark, ColorMix.Lerp(Dark, Amber, -2));
            Assert.Equal(Amber, ColorMix.Lerp(Dark, Amber, 3));
        }

        [Fact]
        public void Lerp_TwoColorsWithAlpha_MixesTheAlphaToo()
        {
            var result = ColorMix.Lerp(Color.FromArgb(0, 10, 20, 30), Color.FromArgb(200, 10, 20, 30), 0.5);

            Assert.Equal(100, result.A);
        }

        [Fact]
        public void Luminance_BlackWhiteGreenAndBlue_GivesTheExpectedOrder()
        {
            Assert.Equal(0, ColorMix.Luminance(Color.FromRgb(0, 0, 0)), 6);
            Assert.Equal(1, ColorMix.Luminance(Color.FromRgb(255, 255, 255)), 6);
            Assert.True(ColorMix.Luminance(Color.FromRgb(0, 255, 0)) > ColorMix.Luminance(Color.FromRgb(0, 0, 255)));
        }

        [Fact]
        public void Contrast_BlackOnWhiteAndOneColor_GivesTwentyOneAndOneInAnyOrder()
        {
            var black = Color.FromRgb(0, 0, 0);
            var white = Color.FromRgb(255, 255, 255);

            Assert.Equal(21, ColorMix.Contrast(black, white), 6);
            Assert.Equal(21, ColorMix.Contrast(white, black), 6);
            Assert.Equal(1, ColorMix.Contrast(Amber, Amber), 6);
        }

        [Fact]
        public void Over_WithAStrength_IsTheColorOverTheBackground()
        {
            Assert.Equal(Dark, ColorMix.Over(Amber, Dark, 0));
            Assert.Equal(Amber, ColorMix.Over(Amber, Dark, 1));
            Assert.Equal(ColorMix.Lerp(Dark, Amber, 0.2), ColorMix.Over(Amber, Dark, 0.2));
        }
    }
}
