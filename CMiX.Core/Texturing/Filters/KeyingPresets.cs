// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Keying.
    public static class KeyingPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Keying_Chroma", new KeyingModel()),
            Factory("Keying_Chroma_Blue", new KeyingModel
            {
                KeyColor = ColorOf("#FF6F97DB"),
            }),
            Factory("Keep_Color", new KeyingModel
            {
                KeyColor = ColorOf("#FF00FF00"), High = Of("High", 0.2f), Softness = Of("Softness", 0.05f), Invert = Of("Invert", 1f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<string> ColorOf(string value) => new(value);

        private static Preset Factory(string name, KeyingModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
