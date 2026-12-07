// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Spread.
    public static class SpreadPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("CircleSpread", new SpreadModel()),
            Factory("LinearSpread", new SpreadModel { Curve = Of("Curve", 0f) }),
            Factory("RandomSpread", new SpreadModel { Curve = Of("Curve", 0f), Jitter = Of("Jitter", 1f) }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static Preset Factory(string name, SpreadModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
