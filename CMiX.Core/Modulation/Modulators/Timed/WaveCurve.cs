// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Curves;
using CMiX.Core.Tempo;
using VL.Lib.Mathematics;

namespace CMiX.Core.Modulation.Modulators
{
    // The curve of one period of a wave, from 0 to 1, bent by the Easing when the Easing is on.
    // The shapes are the waves of the engine (CosineWave, SineWave, SawtoothWave, TriangleWave, RectangleWave), mapped from -1..1 to 0..1.
    public static class WaveCurve
    {
        private const int Segments = 64;

        public static Curve Of(WaveType waveType, Easing easing)
        {
            if (waveType == WaveType.Rectangle)
                return Rectangle(easing);

            var points = new CurvePoint[Segments + 1];
            for (var i = 0; i <= Segments; i++)
            {
                var x = (float)i / Segments;
                points[i] = new CurvePoint(x, Eased(ValueAt(waveType, x), easing), CurvePointShape.Corner, 0f);
            }
            return new Curve(points);
        }

        // The engine RectangleWave is low before the middle of the period and high from the middle.
        private static Curve Rectangle(Easing easing)
        {
            var low = Eased(0f, easing);
            var high = Eased(1f, easing);
            return new Curve(new[]
            {
                new CurvePoint(0f, low, CurvePointShape.Hold, 0f),
                new CurvePoint(0.5f, high, CurvePointShape.Hold, 0f),
                new CurvePoint(1f, high, CurvePointShape.Smooth, 0f),
            });
        }

        private static float ValueAt(WaveType waveType, float x)
        {
            switch (waveType)
            {
                case WaveType.Cosine:
                    return 0.5f + 0.5f * MathF.Cos(2f * MathF.PI * x);
                case WaveType.Sine:
                    return 0.5f + 0.5f * MathF.Sin(2f * MathF.PI * x);
                case WaveType.Triangle:
                    return TriangleAt(x);
                default:
                    return x;
            }
        }

        private static float TriangleAt(float x)
        {
            if (x < 0.5f)
                return 2f * x;
            return 2f - 2f * x;
        }

        private static float Eased(float value, Easing easing)
        {
            if (!easing.IsEnabled.Value)
                return value;
            return TweenerFloat32.Tween(value, easing.Transition.Value, easing.Mode.Value);
        }
    }
}
