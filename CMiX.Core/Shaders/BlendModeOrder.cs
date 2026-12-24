// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Shaders;

// The order of the blend modes in a list of the UI: the modes of Photoshop first, then the other modes. Each line is one group.
public static class BlendModeOrder
{
    public static IReadOnlyList<IReadOnlyList<BlendMode>> Groups { get; } =
    [
        [BlendMode.Normal],
        [BlendMode.Darken, BlendMode.Multiply, BlendMode.ColorBurn, BlendMode.LinearBurn, BlendMode.DarkerColor],
        [BlendMode.Lighten, BlendMode.Screen, BlendMode.ColorDodge, BlendMode.Add, BlendMode.LighterColor],
        [BlendMode.Overlay, BlendMode.SoftLight, BlendMode.HardLight, BlendMode.VividLight, BlendMode.LinearLight, BlendMode.PinLight, BlendMode.HardMix],
        [BlendMode.Difference, BlendMode.Exclusion, BlendMode.Subtract, BlendMode.Divide],
        [BlendMode.Hue, BlendMode.Saturation, BlendMode.Color, BlendMode.Lightness],
        [BlendMode.Average, BlendMode.Interpolation, BlendMode.GeometricMean, BlendMode.GrainExtract, BlendMode.GrainMerge],
        [BlendMode.EasyDodge, BlendMode.EasyBurn, BlendMode.PNormA, BlendMode.SuperLight],
        [BlendMode.Reflect, BlendMode.Glow, BlendMode.Freeze, BlendMode.Heat],
        [BlendMode.Negation, BlendMode.AdditiveSubtractive, BlendMode.Phoenix, BlendMode.ModuloShift],
        [BlendMode.Value, BlendMode.Red, BlendMode.Green, BlendMode.Blue, BlendMode.Cyan, BlendMode.Magenta, BlendMode.Yellow, BlendMode.Black],
    ];

    public static IReadOnlyList<BlendMode> All { get; } = Groups.SelectMany(group => group).ToList();

    // The first mode of each group but the first group: a list shows a line above it.
    public static IReadOnlyList<BlendMode> GroupStarts { get; } = Groups.Skip(1).Select(group => group[0]).ToList();
}
