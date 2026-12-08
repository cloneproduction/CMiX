// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The gradient of Gradient. The order matches the switch of CMiXGradient_TextureFX.sdsl.
public enum GradientKind
{
    Linear,
    Radial,
    Angular,
    Diamond
}
