// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using Xunit;

namespace CMiX.Core.Tests.Curves
{
    public class CurveStripTests
    {
        private const int Precision = 4;

        private static IReadOnlyList<float> FloatsOf(Curve master, Curve red, int width) =>
            CurveStrip.Floats(master, red, Curve.Identity(), Curve.Identity(), Curve.Identity(), width);

        [Fact]
        public void Floats_Identity_GivesARamp()
        {
            var floats = FloatsOf(Curve.Identity(), Curve.Identity(), 5);

            Assert.Equal(20, floats.Count);
            for (var i = 0; i < 5; i++)
            {
                for (var c = 0; c < 4; c++)
                    Assert.Equal(i / 4f, floats[i * 4 + c], Precision);
            }
        }

        [Fact]
        public void Floats_RedAndMaster_AppliesMasterFirst()
        {
            var master = Curve.Flat(0.25f);
            var red = new Curve(new[]
            {
                new CurvePoint(0f, 0f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.2f, 0.9f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.5f, 0.1f, CurvePointShape.Smooth, 0f),
                new CurvePoint(1f, 0.1f, CurvePointShape.Smooth, 0f),
            });

            var floats = FloatsOf(master, red, 3);

            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(0.9f, floats[i * 4], Precision);
                Assert.Equal(0.25f, floats[i * 4 + 1], Precision);
                Assert.Equal(0.25f, floats[i * 4 + 2], Precision);
                Assert.Equal(i / 2f, floats[i * 4 + 3], Precision);
            }
        }

        [Fact]
        public void Floats_TexelI_HoldsXOfIOverWidthMinusOne()
        {
            var alpha = Curve.Identity();
            var floats = CurveStrip.Floats(Curve.Identity(), Curve.Identity(), Curve.Identity(), Curve.Identity(), alpha, 256);
            var single = CurveStrip.Floats(Curve.Identity(), Curve.Identity(), Curve.Identity(), Curve.Identity(), alpha, 1);

            Assert.Equal(1024, floats.Count);
            Assert.Equal(0f, floats[3], Precision);
            Assert.Equal(100 / 255f, floats[100 * 4 + 3], Precision);
            Assert.Equal(1f, floats[255 * 4 + 3], Precision);
            Assert.Equal(0f, single[3], Precision);
        }
    }
}
