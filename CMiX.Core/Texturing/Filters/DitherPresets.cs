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
            Factory("Dither", new DitherModel()),
            Factory("Dither PS1", new DitherModel
            {
                Levels = Of("Levels", 32f), Bias = Of("Bias", 0f),
            }),
            Factory("Quantize", new DitherModel
            {
                Levels = Of("Levels", 11f), Dither = Of("Dither", 0f),
            }),
            Factory("Posterize", new DitherModel
            {
                Levels = Of("Levels", 5f), Dither = Of("Dither", 0f), Softness = Of("Softness", 0.1f),
            }),
            Factory("NoiseDithering", new DitherModel
            {
                Levels = Of("Levels", 256f), DitherNoise = Of("Dither Noise", 1f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static Preset Factory(string name, DitherModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
