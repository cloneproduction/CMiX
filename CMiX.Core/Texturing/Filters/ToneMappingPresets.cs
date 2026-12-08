// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ToneMapping.
    public static class ToneMappingPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Reinhard", new ToneMappingModel()),
            Preset.Named("Reinhard_Modified", new ToneMappingModel
            {
                Curve = CurveOf(ToneMappingCurve.ReinhardModified), WhiteLevel = Of("White Level", 4f),
            }),
            Preset.Named("Exponential", new ToneMappingModel { Curve = CurveOf(ToneMappingCurve.Exponential) }),
            Preset.Named("Logarithmic", new ToneMappingModel { Curve = CurveOf(ToneMappingCurve.Logarithmic) }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<ToneMappingCurve> CurveOf(ToneMappingCurve value) => new(value);
    }
}
