// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters;

public partial class ToneMappingFilmicU2 : ToneMappingBase
{
    public ToneMappingFilmicU2(PartFactory parts) : base(parts)
    {
        ShoulderStrength = parts.Modulatable<float>().Labeled(nameof(ShoulderStrength));
        LinearStrength = parts.Modulatable<float>().Labeled(nameof(LinearStrength));
        LinearAngle = parts.Modulatable<float>().Labeled(nameof(LinearAngle));
        ToeStrength = parts.Modulatable<float>().Labeled(nameof(ToeStrength));
        ToeNumerator = parts.Modulatable<float>().Labeled(nameof(ToeNumerator));
        ToeDenominator = parts.Modulatable<float>().Labeled(nameof(ToeDenominator));
        LinearWhite = parts.Modulatable<float>().Labeled(nameof(LinearWhite));

        // The order of the shader pins.
        Bindables =
        [
            Exposure, KeyValue, AverageLuminance, ShoulderStrength, LinearStrength, LinearAngle,
            ToeStrength, ToeNumerator, ToeDenominator, LinearWhite, MaxValue, Amount
        ];
    }

    public ModulatableValue<float> ShoulderStrength { get; }
    public ModulatableValue<float> LinearStrength { get; }
    public ModulatableValue<float> LinearAngle { get; }
    public ModulatableValue<float> ToeStrength { get; }
    public ModulatableValue<float> ToeNumerator { get; }
    public ModulatableValue<float> ToeDenominator { get; }
    public ModulatableValue<float> LinearWhite { get; }

    [ObservableProperty]
    private bool curveIsExpanded;
}
