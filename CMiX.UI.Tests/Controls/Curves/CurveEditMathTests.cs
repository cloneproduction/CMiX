// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Curves;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    // The same values as CurveMathTests in CMiX.Core.Tests.
    public class CurveEditMathTests
    {
        private const float Tolerance = 1e-5f;

        private static CurvePoint Smooth(float x, float y) => new(x, y, CurvePointShape.Smooth, 0f);
        private static CurvePoint Corner(float x, float y) => new(x, y, CurvePointShape.Corner, 0f);
        private static CurvePoint Hold(float x, float y) => new(x, y, CurvePointShape.Hold, 0f);

        [Fact]
        public void ToneAt_Identity_ReturnsX()
        {
            var points = CurveEdit.Identity().Points;

            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100f;
                Assert.Equal(x, CurveEditMath.ToneAt(points, x), Tolerance);
            }
        }

        [Fact]
        public void ToneAt_HoldPoint_KeepsTheValue()
        {
            var points = new[] { Hold(0f, 0.2f), Smooth(0.5f, 0.8f), Smooth(1f, 1f) };

            Assert.Equal(0.2f, CurveEditMath.ToneAt(points, 0f), Tolerance);
            Assert.Equal(0.2f, CurveEditMath.ToneAt(points, 0.25f), Tolerance);
            Assert.Equal(0.2f, CurveEditMath.ToneAt(points, 0.49f), Tolerance);
            Assert.Equal(0.9f, CurveEditMath.ToneAt(points, 0.75f), Tolerance);
        }

        [Fact]
        public void TimeAt_HoldPoint_KeepsTheValue()
        {
            var points = new[] { Hold(0f, 0.7f), Smooth(0.5f, 0f), Smooth(1f, 1f) };

            Assert.Equal(0.7f, CurveEditMath.TimeAt(points, 0f), Tolerance);
            Assert.Equal(0.7f, CurveEditMath.TimeAt(points, 0.25f), Tolerance);
            Assert.Equal(0.7f, CurveEditMath.TimeAt(points, 0.49f), Tolerance);
            Assert.Equal(0.5f, CurveEditMath.TimeAt(points, 0.75f), Tolerance);
        }

        [Fact]
        public void TimeAt_CornerWithBendZero_IsLinear()
        {
            var points = new[] { Corner(0f, 0.2f), Corner(0.6f, 1f), Corner(1f, 0f) };

            Assert.Equal(0.2f, CurveEditMath.TimeAt(points, 0f), Tolerance);
            Assert.Equal(0.6f, CurveEditMath.TimeAt(points, 0.3f), Tolerance);
            Assert.Equal(1f, CurveEditMath.TimeAt(points, 0.6f), Tolerance);
            Assert.Equal(0.5f, CurveEditMath.TimeAt(points, 0.8f), Tolerance);
            Assert.Equal(0f, CurveEditMath.TimeAt(points, 1f), Tolerance);
        }

        [Fact]
        public void TimeAt_SmoothPoints_FollowsToneAt()
        {
            var points = new[] { Smooth(0f, 0.2f), Smooth(0.3f, 0.9f), Smooth(0.6f, 0.4f), Smooth(1f, 1f) };

            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100f;
                Assert.Equal(CurveEditMath.ToneAt(points, x), CurveEditMath.TimeAt(points, x), Tolerance);
            }
        }

        [Fact]
        public void TimeAt_CornerPoint_UsesTheBend()
        {
            var up = new[] { new CurvePoint(0f, 0f, CurvePointShape.Corner, 0.5f), Corner(1f, 1f) };
            var down = new[] { new CurvePoint(0f, 0f, CurvePointShape.Corner, -0.5f), Corner(1f, 1f) };

            Assert.True(CurveEditMath.TimeAt(up, 0.5f) < 0.5f);
            Assert.True(CurveEditMath.TimeAt(down, 0.5f) > 0.5f);
            Assert.Equal(1f, CurveEditMath.TimeAt(up, 1f), Tolerance);
        }
    }
}
