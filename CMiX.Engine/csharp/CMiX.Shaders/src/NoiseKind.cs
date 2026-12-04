// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The noise of Noise and Fbm. The order matches the switch of SmoothNoise in CMiXNoiseHash.sdsl.
public enum NoiseKind
{
    // A smooth noise of hashed values at the cell corners.
    Value = 0,
    // A smooth noise of hashed directions at the cell corners, as Perlin noise.
    Gradient = 1,
    // One value per composition texel. Fbm renders Value for it.
    White = 2
}
