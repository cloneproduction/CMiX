// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Curves
{
    // The preset curves of the editor: Tone for a color curve, Time for a curve that plays on the beat.
    public static class CurvePresets
    {
        public static IReadOnlyList<CurvePreset> Tone { get; } = new[]
        {
            new CurvePreset("Linear", Curve.Identity()),
            new CurvePreset("Contrast", new Curve(new[] { Smooth(0f, 0f), Smooth(0.25f, 0.15f), Smooth(0.75f, 0.85f), Smooth(1f, 1f) })),
            new CurvePreset("Soft contrast", new Curve(new[] { Smooth(0f, 0f), Smooth(0.25f, 0.21f), Smooth(0.75f, 0.79f), Smooth(1f, 1f) })),
            new CurvePreset("Fade", new Curve(new[] { Smooth(0f, 0.12f), Smooth(0.5f, 0.52f), Smooth(1f, 0.92f) })),
            new CurvePreset("Invert", new Curve(new[] { Smooth(0f, 1f), Smooth(1f, 0f) })),
            new CurvePreset("Posterize 4", new Curve(new[]
            {
                new CurvePoint(0f, 0f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.25f, 0.333f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.5f, 0.667f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.75f, 1f, CurvePointShape.Hold, 0f),
                new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
            })),
        };

        public static IReadOnlyList<CurvePreset> Time { get; } = new[]
        {
            new CurvePreset("Ramp up", new Curve(new[]
            {
                new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f),
                new CurvePoint(0.999f, 1f, CurvePointShape.Hold, 0f),
                new CurvePoint(1f, 0f, CurvePointShape.Smooth, 0f),
            })),
            new CurvePreset("Ramp down", new Curve(new[] { Smooth(0f, 1f), Smooth(1f, 0f) })),
            new CurvePreset("Triangle", new Curve(new[] { Smooth(0f, 0f), Smooth(0.5f, 1f), Smooth(1f, 0f) })),
            new CurvePreset("Sine", new Curve(new[]
            {
                new CurvePoint(0f, 0.5f, CurvePointShape.Smooth, -0.6f),
                new CurvePoint(0.25f, 1f, CurvePointShape.Smooth, 0.6f),
                new CurvePoint(0.5f, 0.5f, CurvePointShape.Smooth, -0.6f),
                new CurvePoint(0.75f, 0f, CurvePointShape.Smooth, 0.6f),
                new CurvePoint(1f, 0.5f, CurvePointShape.Smooth, 0f),
            })),
            new CurvePreset("Square", new Curve(new[]
            {
                new CurvePoint(0f, 1f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.5f, 0f, CurvePointShape.Hold, 0f),
                new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
            })),
            new CurvePreset("Steps", new Curve(new[]
            {
                new CurvePoint(0f, 0.2f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.25f, 0.8f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.5f, 0.45f, CurvePointShape.Hold, 0f),
                new CurvePoint(0.75f, 1f, CurvePointShape.Hold, 0f),
                new CurvePoint(1f, 0.2f, CurvePointShape.Smooth, 0f),
            })),
        };

        private static CurvePoint Smooth(float x, float y) => new(x, y, CurvePointShape.Smooth, 0f);
    }
}
