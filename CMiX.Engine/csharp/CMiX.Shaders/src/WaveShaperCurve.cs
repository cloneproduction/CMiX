// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Shaders;

// The wave of Color Wave Shaper. The order matches the switch of CMiXColorWaveShaper_TextureFX.sdsl.
public enum WaveShaperCurve
{
    Linear,
    Inverse,
    Triangle,
    Sine,
    Square,
    Sawtooth
}
