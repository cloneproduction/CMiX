// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters;

public partial class ToneMappingChannel : ToneMappingBase
{
    public ToneMappingChannel(PartFactory parts) : base(parts)
    {
        Curve = parts.Value<ToneMappingChannelCurve>().Labeled(nameof(Curve));

        // The order of the shader pins.
        Bindables = [Exposure, KeyValue, AverageLuminance, MaxValue, Amount];
    }

    public GenericValue<ToneMappingChannelCurve> Curve { get; }

    [ObservableProperty]
    private bool luminanceIsExpanded;
}
