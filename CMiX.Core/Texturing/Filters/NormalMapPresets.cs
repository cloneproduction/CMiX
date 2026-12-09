// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of NormalMap.
    public static class NormalMapPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("NormalMap", new NormalMapModel()),
            Preset.Named("NormalGlow", new NormalMapModel
            {
                Read = new GenericValueModel<Read>(Shaders.Read.Max), Strength = Of("Strength", 1f), Mip = Of("Mip", 1f),
                Shape = Of("Shape", 1f), Levels = ModulatableValueModel<int>.Of("Levels", 7), FlipY = Of("Flip Y", 0f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
