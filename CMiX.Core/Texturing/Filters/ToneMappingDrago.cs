// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters;

public partial class ToneMappingDrago : ToneMappingBase
{
    public ToneMappingDrago(PartFactory parts) : base(parts)
    {
        WhiteLevel = parts.Modulatable<float>().Labeled(nameof(WhiteLevel));
        Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
        Saturation = parts.Modulatable<float>().Labeled(nameof(Saturation));

        // The order of the shader pins.
        Bindables = [Exposure, KeyValue, AverageLuminance, WhiteLevel, Bias, Saturation, MaxValue, Amount];
    }

    public ModulatableValue<float> WhiteLevel { get; }
    public ModulatableValue<float> Bias { get; }
    public ModulatableValue<float> Saturation { get; }

    [ObservableProperty]
    private bool luminanceIsExpanded;
}
