// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Shaders;

// The order of the blend modes in a list of the UI: the modes of Photoshop first, then the other modes. Each line is one group.
public static class BlendModeOrder
{
    public static IReadOnlyList<BlendMode> All { get; } =
    [
        BlendMode.Normal,
        BlendMode.Darken, BlendMode.Multiply, BlendMode.ColorBurn, BlendMode.LinearBurn, BlendMode.DarkerColor,
        BlendMode.Lighten, BlendMode.Screen, BlendMode.ColorDodge, BlendMode.Add, BlendMode.LighterColor,
        BlendMode.Overlay, BlendMode.Softlight, BlendMode.Hardlight, BlendMode.VividLight, BlendMode.LinearLight, BlendMode.Pinlight, BlendMode.HardMix,
        BlendMode.Difference, BlendMode.Exclusion, BlendMode.Subtract, BlendMode.Divide,
        BlendMode.Hue, BlendMode.Saturation, BlendMode.Color, BlendMode.Lightness,
        BlendMode.Average, BlendMode.Interpolation, BlendMode.GeometricMean, BlendMode.GrainExtract, BlendMode.GrainMerge,
        BlendMode.EasyDodge, BlendMode.EasyBurn, BlendMode.PNormA, BlendMode.SuperLight,
        BlendMode.Reflect, BlendMode.Glow, BlendMode.Freeze, BlendMode.Heat,
        BlendMode.Negation, BlendMode.AdditiveSubstractive, BlendMode.Phoenix, BlendMode.ModuloShift,
        BlendMode.Value, BlendMode.Red, BlendMode.Green, BlendMode.Blue, BlendMode.Cyan, BlendMode.Magenta, BlendMode.Yellow, BlendMode.Black,
    ];
}
