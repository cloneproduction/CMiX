// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

// The order matches the switch of CMiXBlendModes.sdsl. A test checks it.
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
    SoftLight,
    ColorDodge,
    Reflect,
    HardMix,
    Freeze,
    PinLight,
    HardLight,
    VividLight,
    LinearLight,
    Difference,
    Exclusion,
    Subtract,
    Divide,
    Negation,
    AdditiveSubtractive,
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
    Black,
    EasyDodge,
    EasyBurn,
    [Description("P-Norm A")]
    PNormA,
    SuperLight,
    Interpolation,
    ModuloShift
}
