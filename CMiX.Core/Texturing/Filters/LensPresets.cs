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
            Preset.Named("Twirl", new LensModel()),
            Preset.Named("Magnify", new LensModel
            {
                Twirl = Of(0f), Magnify = ModulatableVector2Model.Of(1f, 1f), Radius = Of(0.5f), Softness = Of(0.5f),
            }),
            Preset.Named("Rings", new LensModel
            {
                Twirl = Of(0f), Rings = Of(0.01f), RingCount = Of(8f), Softness = Of(1f),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);
    }
}
