// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class ToneMappingDrago : TextureFilterBase
    {
        public ToneMappingDrago(PartFactory parts) : base(parts)
        {
            Exposure = parts.Modulatable<float>().Labeled(nameof(Exposure));
            KeyValue = parts.Modulatable<float>().Labeled(nameof(KeyValue));
            AverageLuminance = parts.Modulatable<float>().Labeled(nameof(AverageLuminance));
            WhiteLevel = parts.Modulatable<float>().Labeled(nameof(WhiteLevel));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            Saturation = parts.Modulatable<float>().Labeled(nameof(Saturation));
            MaxValue = parts.Modulatable<float>().Labeled(nameof(MaxValue));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));

            // The order of the shader pins.
            Bindables = new() { Exposure, KeyValue, AverageLuminance, WhiteLevel, Bias, Saturation, MaxValue, Amount };
        }

        public ModulatableValue<float> Exposure { get; }
        public ModulatableValue<float> KeyValue { get; }
        public ModulatableValue<float> AverageLuminance { get; }
        public ModulatableValue<float> WhiteLevel { get; }
        public ModulatableValue<float> Bias { get; }
        public ModulatableValue<float> Saturation { get; }
        public ModulatableValue<float> MaxValue { get; }
        public ModulatableValue<float> Amount { get; }

        [ObservableProperty]
        private bool luminanceIsExpanded;
    }
}
