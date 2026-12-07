// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of PolarToCartesian.
    public static class PolarToCartesianPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Polar To Cartesian", new PolarToCartesianModel
            {
                Amount = Of("Amount", 1f), Radius = Of("Radius", 0.5f),
            }),
        };

        private static Preset Factory(string name, PolarToCartesianModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
