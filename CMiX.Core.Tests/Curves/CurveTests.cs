// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using Xunit;

namespace CMiX.Core.Tests.Curves
{
    public class CurveTests
    {
        [Fact]
        public void Equals_SamePoints_AreEqual()
        {
            var first = new Curve(new[] { new CurvePoint(0f, 0.1f, CurvePointShape.Hold, 0f), new CurvePoint(1f, 0.9f, CurvePointShape.Smooth, 0.5f) });
            var second = new Curve(new[] { new CurvePoint(0f, 0.1f, CurvePointShape.Hold, 0f), new CurvePoint(1f, 0.9f, CurvePointShape.Smooth, 0.5f) });

            Assert.Equal(first, second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.Equal(Curve.Identity(), Curve.Identity());
            Assert.NotEqual(Curve.Identity(), Curve.Flat(0.5f));
        }
    }
}
