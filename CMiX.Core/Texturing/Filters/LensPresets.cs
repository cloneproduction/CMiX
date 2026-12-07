// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Lens.
    public static class LensPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Twirl", new LensModel
            {
                Twirl = Of("Twirl", 0.25f), Radius = Of("Radius", 0.5f), Softness = Of("Softness", 1f),
            }),
            Factory("Magnify", new LensModel
            {
                Magnify = ModulatableVector2Model.Of(1f, 1f), Radius = Of("Radius", 0.5f), Softness = Of("Softness", 0.5f),
            }),
            Factory("Polar To Cartesian", new LensModel
            {
                Polar = Of("Polar", 1f), Radius = Of("Radius", 0.5f),
            }),
            Factory("Rings", new LensModel
            {
                Rings = Of("Rings", 0.01f), RingCount = Of("Ring Count", 8f), Softness = Of("Softness", 1f),
            }),
        };

        private static Preset Factory(string name, LensModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
