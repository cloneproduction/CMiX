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
            Factory("NormalMap", new NormalMapModel()),
            Factory("NormalGlow", new NormalMapModel
            {
                Read = new GenericValueModel<Read>(Shaders.Read.Max), Strength = Of("Strength", 1f), Mip = Of("Mip", 1f),
                Shape = Of("Shape", 1f), Levels = new GenericValueModel<int>(7), FlipY = Of("Flip Y", 0f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static Preset Factory(string name, NormalMapModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
