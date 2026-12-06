// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ColorGrading.
    public static class ColorGradingPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Neutral", new ColorGradingModel()),
            Factory("HSCB", new ColorGradingModel
            {
                Contrast = Of("Contrast", 0.2f), Saturation = Of("Saturation", 1.2f),
            }),
            Factory("Levels", new ColorGradingModel
            {
                InLow = Of("In Low", 0.1f), InHigh = Of("In High", 0.9f), Clip = Of("Clip", 1f),
            }),
            Factory("Vibrance", new ColorGradingModel { Vibrance = ColorOf("#FFFFFFFF") }),
            Factory("Bias", new ColorGradingModel { Gamma = ColorOf("#FF494949") }),
            Factory("Invert", new ColorGradingModel { Invert = Of("Invert", 1f) }),
            Factory("Clamp", new ColorGradingModel { Clip = Of("Clip", 1f) }),
        };

        private static Preset Factory(string name, ColorGradingModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<string> ColorOf(string value) => new(value);
    }
}
