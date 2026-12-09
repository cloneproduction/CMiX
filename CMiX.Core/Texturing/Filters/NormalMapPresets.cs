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
                Read = new GenericValueModel<Read>(Shaders.Read.Max), Strength = Of(1f), Mip = Of(1f),
                Shape = Of(1f), Levels = ModulatableValueModel<int>.Of(7), FlipY = Of(0f),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);
    }
}
