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
            Factory("Twirl", new LensModel()),
            Factory("Magnify", new LensModel
            {
                Twirl = Of("Twirl", 0f), Magnify = ModulatableVector2Model.Of(1f, 1f), Radius = Of("Radius", 0.5f), Softness = Of("Softness", 0.5f),
            }),
            Factory("Rings", new LensModel
            {
                Twirl = Of("Twirl", 0f), Rings = Of("Rings", 0.01f), RingCount = Of("Ring Count", 8f), Softness = Of("Softness", 1f),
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
