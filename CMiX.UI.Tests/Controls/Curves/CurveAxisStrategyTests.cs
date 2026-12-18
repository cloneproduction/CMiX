// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Curves;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    public class CurveAxisStrategyTests
    {
        private static readonly CurvePoint[] Points =
        {
            new(0f, 0.2f, CurvePointShape.Smooth, 0f),
            new(0.4f, 0.9f, CurvePointShape.Hold, 0f),
            new(1f, 0.1f, CurvePointShape.Corner, 0f),
        };

        [Fact]
        public void Aspect_TimeAxis_IsHalfAndAQuarterWhenReadOnly()
        {
            var time = CurveAxisStrategy.Of(CurveAxis.Time);

            Assert.Equal(0.5, time.Aspect(false));
            Assert.Equal(0.25, time.Aspect(true));
        }

        [Fact]
        public void Aspect_ValueAxis_IsSquareInBothModes()
        {
            var value = CurveAxisStrategy.Of(CurveAxis.Value);

            Assert.Equal(1, value.Aspect(false));
            Assert.Equal(1, value.Aspect(true));
        }

        [Fact]
        public void ShowsPlayhead_EachAxis_OnlyTheTimeAxisShowsIt()
        {
            Assert.True(CurveAxisStrategy.Of(CurveAxis.Time).ShowsPlayhead);
            Assert.False(CurveAxisStrategy.Of(CurveAxis.Value).ShowsPlayhead);
        }

        [Fact]
        public void BendsOnAlt_EachAxis_OnlyTheTimeAxisBends()
        {
            Assert.True(CurveAxisStrategy.Of(CurveAxis.Time).BendsOnAlt);
            Assert.False(CurveAxisStrategy.Of(CurveAxis.Value).BendsOnAlt);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.25f)]
        [InlineData(0.6f)]
        [InlineData(1f)]
        public void ValueAt_EachAxis_GivesTheMathOfItsAxis(float x)
        {
            Assert.Equal(CurveEditMath.TimeAt(Points, x), CurveAxisStrategy.Of(CurveAxis.Time).ValueAt(Points, x));
            Assert.Equal(CurveEditMath.ToneAt(Points, x), CurveAxisStrategy.Of(CurveAxis.Value).ValueAt(Points, x));
        }
    }
}
