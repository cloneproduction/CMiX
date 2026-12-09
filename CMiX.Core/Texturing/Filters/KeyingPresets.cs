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
            Preset.Named("Keying_Chroma", new KeyingModel()),
            Preset.Named("Keying_Chroma_Blue", new KeyingModel
            {
                KeyColor = ColorOf("#FF6F97DB"),
            }),
            Preset.Named("Keep_Color", new KeyingModel
            {
                KeyColor = ColorOf("#FF00FF00"), High = Of(0.2f), Softness = Of(0.05f), Invert = Of(1f),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);

        private static GenericValueModel<string> ColorOf(string value) => new(value);
    }
}
