// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using Xunit;

namespace CMiX.Core.Tests.Curves
{
    public class CurveMathTests
    {
        private const float Tolerance = 1e-5f;

        private static CurvePoint Smooth(float x, float y) => new(x, y, CurvePointShape.Smooth, 0f);
        private static CurvePoint Corner(float x, float y) => new(x, y, CurvePointShape.Corner, 0f);
        private static CurvePoint Hold(float x, float y) => new(x, y, CurvePointShape.Hold, 0f);

        [Fact]
        public void ToneAt_Identity_ReturnsX()
        {
            var curve = Curve.Identity();

            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100f;
                Assert.Equal(x, CurveMath.ToneAt(curve, x), Tolerance);
            }
        }

        [Fact]
        public void ToneAt_CornerPoint_MakesAKink()
        {
            var corner = new Curve(new[] { Smooth(0f, 0f), Corner(0.5f, 0.8f), Smooth(1f, 1f) });
            var smooth = new Curve(new[] { Smooth(0f, 0f), Smooth(0.5f, 0.8f), Smooth(1f, 1f) });
            const float step = 0.001f;

            var cornerLeft = (CurveMath.ToneAt(corner, 0.5f) - CurveMath.ToneAt(corner, 0.5f - step)) / step;
            var cornerRight = (CurveMath.ToneAt(corner, 0.5f + step) - CurveMath.ToneAt(corner, 0.5f)) / step;
            var smoothLeft = (CurveMath.ToneAt(smooth, 0.5f) - CurveMath.ToneAt(smooth, 0.5f - step)) / step;
            var smoothRight = (CurveMath.ToneAt(smooth, 0.5f + step) - CurveMath.ToneAt(smooth, 0.5f)) / step;

            Assert.Equal(1.6f, cornerLeft, 0.01f);
            Assert.Equal(0.4f, cornerRight, 0.01f);
            Assert.True(Math.Abs(smoothLeft - smoothRight) < 0.05f);
        }

        [Fact]
        public void ToneAt_AnyCurve_StaysInRangeAndNeverOvershoots()
        {
            var points = new[]
            {
                Smooth(0f, 0f), Smooth(0.2f, 0.9f), Smooth(0.25f, 0.1f), Smooth(0.6f, 0.15f),
                Corner(0.7f, 1f), Smooth(0.8f, 0.4f), Smooth(1f, 0.95f),
            };
            var curve = new Curve(points);

            for (var i = 0; i <= 1000; i++)
            {
                var x = i / 1000f;
                var y = CurveMath.ToneAt(curve, x);
                var k = 0;
                while (k < points.Length - 2 && x > points[k + 1].X)
                    k++;
                var low = Math.Min(points[k].Y, points[k + 1].Y);
                var high = Math.Max(points[k].Y, points[k + 1].Y);

                Assert.InRange(y, 0f, 1f);
                Assert.InRange(y, low - Tolerance, high + Tolerance);
            }
        }

        [Fact]
        public void ToneAt_HoldPoint_KeepsTheValue()
        {
            var curve = new Curve(new[] { Hold(0f, 0.2f), Smooth(0.5f, 0.8f), Smooth(1f, 1f) });

            Assert.Equal(0.2f, CurveMath.ToneAt(curve, 0f), Tolerance);
            Assert.Equal(0.2f, CurveMath.ToneAt(curve, 0.25f), Tolerance);
            Assert.Equal(0.2f, CurveMath.ToneAt(curve, 0.49f), Tolerance);
            Assert.Equal(0.9f, CurveMath.ToneAt(curve, 0.75f), Tolerance);
        }

        [Fact]
        public void TimeAt_HoldPoint_KeepsTheValue()
        {
            var curve = new Curve(new[] { Hold(0f, 0.7f), Smooth(0.5f, 0f), Smooth(1f, 1f) });

            Assert.Equal(0.7f, CurveMath.TimeAt(curve, 0f), Tolerance);
            Assert.Equal(0.7f, CurveMath.TimeAt(curve, 0.25f), Tolerance);
            Assert.Equal(0.7f, CurveMath.TimeAt(curve, 0.49f), Tolerance);
            Assert.Equal(0.5f, CurveMath.TimeAt(curve, 0.75f), Tolerance);
        }

        [Fact]
        public void TimeAt_CornerWithBendZero_IsLinear()
        {
            var curve = new Curve(new[] { Corner(0f, 0.2f), Corner(0.6f, 1f), Corner(1f, 0f) });

            Assert.Equal(0.2f, CurveMath.TimeAt(curve, 0f), Tolerance);
            Assert.Equal(0.6f, CurveMath.TimeAt(curve, 0.3f), Tolerance);
            Assert.Equal(1f, CurveMath.TimeAt(curve, 0.6f), Tolerance);
            Assert.Equal(0.5f, CurveMath.TimeAt(curve, 0.8f), Tolerance);
            Assert.Equal(0f, CurveMath.TimeAt(curve, 1f), Tolerance);
        }

        [Fact]
        public void TimeAt_SmoothPoints_FollowsToneAt()
        {
            var curve = new Curve(new[] { Smooth(0f, 0.2f), Smooth(0.3f, 0.9f), Smooth(0.6f, 0.4f), Smooth(1f, 1f) });

            for (var i = 0; i <= 100; i++)
            {
                var x = i / 100f;
                Assert.Equal(CurveMath.ToneAt(curve, x), CurveMath.TimeAt(curve, x), Tolerance);
            }
        }

        [Fact]
        public void TimeAt_CornerPoint_UsesTheBend()
        {
            var up = new Curve(new[] { new CurvePoint(0f, 0f, CurvePointShape.Corner, 0.5f), Corner(1f, 1f) });
            var down = new Curve(new[] { new CurvePoint(0f, 0f, CurvePointShape.Corner, -0.5f), Corner(1f, 1f) });

            Assert.True(CurveMath.TimeAt(up, 0.5f) < 0.5f);
            Assert.True(CurveMath.TimeAt(down, 0.5f) > 0.5f);
            Assert.Equal(1f, CurveMath.TimeAt(up, 1f), Tolerance);
        }

        [Fact]
        public void ToneAt_SegmentOfWidthZero_ReturnsTheRightPoint()
        {
            var atStart = new Curve(new[] { Smooth(0f, 0.3f), Smooth(0f, 0.7f), Smooth(1f, 1f) });
            var inside = new Curve(new[] { Smooth(0f, 0f), Smooth(0.5f, 0.2f), Smooth(0.5f, 0.8f), Smooth(1f, 1f) });

            Assert.Equal(0.7f, CurveMath.ToneAt(atStart, 0f), Tolerance);
            Assert.Equal(0.7f, CurveMath.TimeAt(atStart, 0f), Tolerance);
            for (var i = 0; i <= 100; i++)
            {
                Assert.True(float.IsFinite(CurveMath.ToneAt(inside, i / 100f)));
                Assert.True(float.IsFinite(CurveMath.TimeAt(inside, i / 100f)));
            }
        }
    }
}
