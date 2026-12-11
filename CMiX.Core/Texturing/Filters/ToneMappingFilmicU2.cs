// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class ToneMappingFilmicU2 : TextureFilterBase
    {
        public ToneMappingFilmicU2(PartFactory parts) : base(parts)
        {
            Exposure = parts.Modulatable<float>().Labeled(nameof(Exposure));
            KeyValue = parts.Modulatable<float>().Labeled(nameof(KeyValue));
            AverageLuminance = parts.Modulatable<float>().Labeled(nameof(AverageLuminance));
            ShoulderStrength = parts.Modulatable<float>().Labeled(nameof(ShoulderStrength));
            LinearStrength = parts.Modulatable<float>().Labeled(nameof(LinearStrength));
            LinearAngle = parts.Modulatable<float>().Labeled(nameof(LinearAngle));
            ToeStrength = parts.Modulatable<float>().Labeled(nameof(ToeStrength));
            ToeNumerator = parts.Modulatable<float>().Labeled(nameof(ToeNumerator));
            ToeDenominator = parts.Modulatable<float>().Labeled(nameof(ToeDenominator));
            LinearWhite = parts.Modulatable<float>().Labeled(nameof(LinearWhite));
            MaxValue = parts.Modulatable<float>().Labeled(nameof(MaxValue));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));

            // The order of the shader pins.
            Bindables = new()
            {
                Exposure, KeyValue, AverageLuminance, ShoulderStrength, LinearStrength, LinearAngle,
                ToeStrength, ToeNumerator, ToeDenominator, LinearWhite, MaxValue, Amount
            };
        }

        public ModulatableValue<float> Exposure { get; }
        public ModulatableValue<float> KeyValue { get; }
        public ModulatableValue<float> AverageLuminance { get; }
        public ModulatableValue<float> ShoulderStrength { get; }
        public ModulatableValue<float> LinearStrength { get; }
        public ModulatableValue<float> LinearAngle { get; }
        public ModulatableValue<float> ToeStrength { get; }
        public ModulatableValue<float> ToeNumerator { get; }
        public ModulatableValue<float> ToeDenominator { get; }
        public ModulatableValue<float> LinearWhite { get; }
        public ModulatableValue<float> MaxValue { get; }
        public ModulatableValue<float> Amount { get; }

        [ObservableProperty]
        private bool curveIsExpanded;
    }
}
