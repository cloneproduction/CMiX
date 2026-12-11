// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class LEDPanel : TextureFilterBase
    {
        public LEDPanel(PartFactory parts) : base(parts)
        {
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Stagger = parts.Modulatable<float>().Labeled(nameof(Stagger));
            MaskBorder = parts.Modulatable<float>().Labeled(nameof(MaskBorder));
            MaskIntensity = parts.Modulatable<float>().Labeled(nameof(MaskIntensity));

            // The order of the shader pins.
            Bindables = new() { Size, Stagger, MaskBorder, MaskIntensity };
        }

        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Stagger { get; }
        public ModulatableValue<float> MaskBorder { get; }
        public ModulatableValue<float> MaskIntensity { get; }

        [ObservableProperty]
        private bool maskIsExpanded;
    }
}
