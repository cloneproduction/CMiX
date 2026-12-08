// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of SetAlpha.
    public static class SetAlphaPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("SetAlpha", new SetAlphaModel()),
            Preset.Named("UnPremultiply", new SetAlphaModel
            {
                Read = ReadOf(Shaders.Read.Alpha), Premultiply = Of("Premultiply", -0.5f),
            }),
            Preset.Named("Premultiply", new SetAlphaModel
            {
                Read = ReadOf(Shaders.Read.Alpha), Premultiply = Of("Premultiply", 1f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<Read> ReadOf(Read value) => new(value);
    }
}
