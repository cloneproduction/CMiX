// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ToneMappingChannel.
    public static class ToneMappingChannelPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Linear", new ToneMappingChannelModel()),
            Factory("Filmic_ALU", new ToneMappingChannelModel
            {
                Curve = new GenericValueModel<ToneMappingChannelCurve>(ToneMappingChannelCurve.FilmicAlu),
            }),
        };

        private static Preset Factory(string name, ToneMappingChannelModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
