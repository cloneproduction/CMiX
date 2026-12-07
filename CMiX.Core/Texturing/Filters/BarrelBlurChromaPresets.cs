// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of BarrelBlurChroma.
    public static class BarrelBlurChromaPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("BarrelBlurChroma", new BarrelBlurChromaModel()),
        };

        private static Preset Factory(string name, BarrelBlurChromaModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
