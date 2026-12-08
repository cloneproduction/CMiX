// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The order matches the switch of CMiXBlendModes.sdsl in this package. A test checks it.
public enum BlendMode
{
    Normal,
    Average,
    GeometricMean,
    Darken,
    Multiply,
    ColorBurn,
    LinearBurn,
    DarkerColor,
    Lighten,
    Screen,
    Add,
    LighterColor,
    Glow,
    Overlay,
    Softlight,
    ColorDodge,
    Reflect,
    HardMix,
    Freeze,
    Pinlight,
    Hardlight,
    VividLight,
    LinearLight,
    Difference,
    Exclusion,
    Subtract,
    Divide,
    Negation,
    AdditiveSubstractive,
    Heat,
    Phoenix,
    GrainExtract,
    GrainMerge,
    Hue,
    Saturation,
    Color,
    Lightness,
    Value,
    Red,
    Green,
    Blue,
    Cyan,
    Magenta,
    Yellow,
    Black
}
