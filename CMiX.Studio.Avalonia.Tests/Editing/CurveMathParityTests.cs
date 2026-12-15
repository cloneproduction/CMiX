// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Curves;
using CMiX.Studio.Avalonia.Editing;
using CMiX.UI.Controls.Curves;
using Xunit;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;

namespace CMiX.Studio.Avalonia.Tests.Editing
{
    // CurveEditMath in CMiX.UI is a copy of CurveMath in Core. The editor draws what the engine plays only when the two agree.
    public class CurveMathParityTests
    {
        private const int Samples = 257;
        private const float Tolerance = 1e-6f;

        // Every preset, and a curve with each shape and a bend in both directions.
        public static IEnumerable<object[]> Curves()
        {
            foreach (var preset in CurvePresets.Tone.Concat(CurvePresets.Time))
                yield return new object[] { preset.Name, preset.Curve };

            yield return new object[] { "Each shape", new Curve(new[]
            {
                new CoreCurvePoint(0f, 0.1f, CoreCurvePointShape.Smooth, 0f),
                new CoreCurvePoint(0.2f, 0.8f, CoreCurvePointShape.Corner, 0.6f),
                new CoreCurvePoint(0.4f, 0.3f, CoreCurvePointShape.Hold, 0f),
                new CoreCurvePoint(0.6f, 0.9f, CoreCurvePointShape.Corner, -0.6f),
                new CoreCurvePoint(0.8f, 0.2f, CoreCurvePointShape.Smooth, 0f),
                new CoreCurvePoint(1f, 0.7f, CoreCurvePointShape.Smooth, 0f),
            }) };
        }

        [Theory]
        [MemberData(nameof(Curves))]
        public void ToneAt_OfCoreAndOfTheEditor_GiveTheSameValues(string name, Curve curve)
        {
            var points = CurveEditSync.PointsOf(curve);

            for (var i = 0; i < Samples; i++)
            {
                var x = i / (float)(Samples - 1);
                Assert.True(System.Math.Abs(CurveMath.ToneAt(curve, x) - CurveEditMath.ToneAt(points, x)) <= Tolerance, $"{name} at {x}");
            }
        }

        [Theory]
        [MemberData(nameof(Curves))]
        public void TimeAt_OfCoreAndOfTheEditor_GiveTheSameValues(string name, Curve curve)
        {
            var points = CurveEditSync.PointsOf(curve);

            for (var i = 0; i < Samples; i++)
            {
                var x = i / (float)(Samples - 1);
                Assert.True(System.Math.Abs(CurveMath.TimeAt(curve, x) - CurveEditMath.TimeAt(points, x)) <= Tolerance, $"{name} at {x}");
            }
        }
    }
}
