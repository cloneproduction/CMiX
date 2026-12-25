// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters;

public partial class ToneMapping : ToneMappingBase
{
    public ToneMapping(PartFactory parts) : base(parts)
    {
        Curve = parts.Value<ToneMappingCurve>().Labeled(nameof(Curve));
        WhiteLevel = parts.Modulatable<float>().Labeled(nameof(WhiteLevel));
        Saturation = parts.Modulatable<float>().Labeled(nameof(Saturation));

        // The order of the shader pins.
        Bindables = [Exposure, KeyValue, AverageLuminance, WhiteLevel, Saturation, MaxValue, Amount];
    }

    public GenericValue<ToneMappingCurve> Curve { get; }
    public ModulatableValue<float> WhiteLevel { get; }
    public ModulatableValue<float> Saturation { get; }

    [ObservableProperty]
    private bool luminanceIsExpanded;
}
