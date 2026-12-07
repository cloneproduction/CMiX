// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ToneMappingDrago.
    public static class ToneMappingDragoPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("ToneMapping_Logarithmic_Drago", new ToneMappingDragoModel()),
        };

        private static Preset Factory(string name, ToneMappingDragoModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
