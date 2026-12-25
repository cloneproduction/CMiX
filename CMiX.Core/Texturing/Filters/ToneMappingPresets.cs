// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters;

// The factory presets of ToneMapping.
public static class ToneMappingPresets
{
    public static IReadOnlyList<Preset> All() =>
    [
        Preset.Named("Reinhard", new ToneMappingModel()),
        Preset.Named("Reinhard Modified", new ToneMappingModel
        {
            Curve = new(ToneMappingCurve.ReinhardModified), WhiteLevel = Of(4f),
        }),
        Preset.Named("Exponential", new ToneMappingModel { Curve = new(ToneMappingCurve.Exponential) }),
        Preset.Named("Logarithmic", new ToneMappingModel { Curve = new(ToneMappingCurve.Logarithmic) }),
    ];
}
