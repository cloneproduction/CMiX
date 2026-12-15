// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Curves;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    public class CurveTextTests
    {
        [Fact]
        public void Format_ACurve_ParsesBackToTheSamePoints()
        {
            var curve = CurveEdit.Identity();
            curve.Load(new[]
            {
                new CurvePoint(0f, 0.1f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.3f, 0.7f, CurvePointShape.Corner, -0.25f),
                new CurvePoint(1f, 0.9f, CurvePointShape.Smooth, 0.5f),
            });

            var text = CurveText.Format(curve);

            Assert.Equal("0,0.1,H,0;0.3,0.7,C,-0.25;1,0.9,S,0.5", text);
            Assert.True(CurveText.TryParse(text, out var points));
            Assert.Equal(curve.Points, points);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("0,0,S,0")]
        [InlineData("0,0,S;1,1,S,0")]
        [InlineData("0,0,S,0;1,abc,S,0")]
        [InlineData("0,0,S,0;1,1.5,S,0")]
        [InlineData("0,0,S,0;1,1,S,2")]
        [InlineData("0.1,0,S,0;1,1,S,0")]
        [InlineData("0,0,S,0;0.9,1,S,0")]
        [InlineData("0,0,S,0;0.6,0.5,S,0;0.4,0.5,S,0;1,1,S,0")]
        public void TryParse_ABadText_ReturnsFalse(string? text)
        {
            Assert.False(CurveText.TryParse(text, out _));
        }

        [Fact]
        public void TryParse_AnUnknownShapeLetter_GivesSmooth()
        {
            Assert.True(CurveText.TryParse("0,0,X,0;0.5,0.5,Q,0;1,1,h,0", out var points));

            Assert.Equal(CurvePointShape.Smooth, points[0].Shape);
            Assert.Equal(CurvePointShape.Smooth, points[1].Shape);
            Assert.Equal(CurvePointShape.Hold, points[2].Shape);
        }
    }
}
