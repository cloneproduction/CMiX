// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace CMiX.UI.Controls.Curves
{
    // A copy of CMiX.Core.Curves.CurveMath for the drawing. CMiX.UI cannot see Core. CurveMathParityTests keeps the two equal.
    public static class CurveEditMath
    {
        private const float MinWidth = 1e-6f;

        // The tone curve: a monotone cubic (Fritsch Carlson) through the points. It never overshoots between two points.
        // A Corner point ends a smooth run. A Hold point keeps its Y to the next point.
        public static float ToneAt(IReadOnlyList<CurvePoint> points, float x)
        {
            x = Math.Clamp(x, 0f, 1f);
            var k = SegmentAt(points, x);
            var a = points[k];
            var b = points[k + 1];
            var width = b.X - a.X;
            if (width <= 0f)
                return Math.Clamp(b.Y, 0f, 1f);
            if (a.Shape == CurvePointShape.Hold)
                return Math.Clamp(a.Y, 0f, 1f);

            var start = RunStart(points, k);
            var end = RunEnd(points, k);
            var slopes = RunSlopes(points, start, end);
            var slopeA = slopes[k - start];
            var slopeB = slopes[k + 1 - start];

            var t = Math.Clamp((x - a.X) / width, 0f, 1f);
            var t2 = t * t;
            var t3 = t2 * t;
            var y = (2f * t3 - 3f * t2 + 1f) * a.Y
                + (t3 - 2f * t2 + t) * width * slopeA
                + (-2f * t3 + 3f * t2) * b.Y
                + (t3 - t2) * width * slopeB;
            return Math.Clamp(y, 0f, 1f);
        }

        // The time curve: a Smooth point follows the tone curve. A Corner point makes a straight line, bent by its Bend.
        // A Hold point keeps its Y to the next point.
        public static float TimeAt(IReadOnlyList<CurvePoint> points, float x)
        {
            x = Math.Clamp(x, 0f, 1f);
            var k = SegmentAt(points, x);
            var a = points[k];
            var b = points[k + 1];
            var width = b.X - a.X;
            if (width <= 0f)
                return b.Y;
            if (a.Shape == CurvePointShape.Hold)
                return a.Y;
            if (a.Shape != CurvePointShape.Corner)
                return ToneAt(points, x);

            var t = Math.Clamp((x - a.X) / width, 0f, 1f);
            return a.Y + (b.Y - a.Y) * Bend(t, a.Bend);
        }

        private static float Bend(float t, float bend)
        {
            var power = MathF.Pow(2f, bend * 3f);
            if (bend >= 0f)
                return MathF.Pow(t, power);
            return 1f - MathF.Pow(1f - t, 1f / power);
        }

        internal static int SegmentAt(IReadOnlyList<CurvePoint> points, float x)
        {
            var k = 0;
            while (k < points.Count - 2 && x > points[k + 1].X)
                k++;
            return k;
        }

        // A run starts at the first point, at a Corner point, or after a Hold point.
        private static int RunStart(IReadOnlyList<CurvePoint> points, int segment)
        {
            var start = segment;
            while (start > 0 && points[start].Shape != CurvePointShape.Corner && points[start - 1].Shape != CurvePointShape.Hold)
                start--;
            return start;
        }

        // A run ends at the last point, at a Corner point, or at a Hold point.
        private static int RunEnd(IReadOnlyList<CurvePoint> points, int segment)
        {
            var end = segment + 1;
            while (end < points.Count - 1 && points[end].Shape == CurvePointShape.Smooth)
                end++;
            return end;
        }

        // The slope at each point of the run, from start to end, limited so that no segment overshoots.
        private static float[] RunSlopes(IReadOnlyList<CurvePoint> points, int start, int end)
        {
            var count = end - start + 1;
            var secants = new float[count - 1];
            for (var i = 0; i < count - 1; i++)
            {
                var a = points[start + i];
                var b = points[start + i + 1];
                secants[i] = (b.Y - a.Y) / Math.Max(MinWidth, b.X - a.X);
            }

            var slopes = new float[count];
            slopes[0] = secants[0];
            slopes[count - 1] = secants[count - 2];
            for (var i = 1; i < count - 1; i++)
            {
                if (secants[i - 1] * secants[i] <= 0f)
                    slopes[i] = 0f;
                else
                    slopes[i] = (secants[i - 1] + secants[i]) / 2f;
            }

            for (var i = 0; i < count - 1; i++)
            {
                if (secants[i] == 0f)
                {
                    slopes[i] = 0f;
                    slopes[i + 1] = 0f;
                    continue;
                }
                var alpha = slopes[i] / secants[i];
                var beta = slopes[i + 1] / secants[i];
                var length = alpha * alpha + beta * beta;
                if (length > 9f)
                {
                    var scale = 3f / MathF.Sqrt(length);
                    slopes[i] = scale * alpha * secants[i];
                    slopes[i + 1] = scale * beta * secants[i];
                }
            }
            return slopes;
        }
    }
}
