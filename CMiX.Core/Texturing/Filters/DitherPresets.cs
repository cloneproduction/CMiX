// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Dither.
    public static class DitherPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Dither", new DitherModel()),
            Preset.Named("Dither PS1", new DitherModel
            {
                Levels = Of(32f), Bias = Of(0f),
            }),
            Preset.Named("Quantize", new DitherModel
            {
                Levels = Of(11f), Dither = Of(0f),
            }),
            Preset.Named("Posterize", new DitherModel
            {
                Levels = Of(5f), Dither = Of(0f), Softness = Of(0.1f),
            }),
            Preset.Named("NoiseDithering", new DitherModel
            {
                Levels = Of(256f), DitherNoise = Of(1f),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);
    }
}
