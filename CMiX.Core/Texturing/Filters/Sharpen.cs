// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Sharpen : TextureFilterBase
    {
        public Sharpen(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Combine = parts.Value<SharpenCombine>().Labeled(nameof(Combine));
            Levels = parts.Modulatable<int>().Labeled(nameof(Levels));
            Shape = parts.Modulatable<float>().Labeled(nameof(Shape));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Clip = parts.Modulatable<float>().Labeled(nameof(Clip));

            // The order of the shader pins.
            Bindables = new() { Amount, Shape, Radius, Clip };
            BindableIntegers = new() { Levels };
        }

        public ModulatableValue<float> Amount { get; }
        public GenericValue<SharpenCombine> Combine { get; set; }
        public ModulatableValue<int> Levels { get; set; }
        public ModulatableValue<float> Shape { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Clip { get; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
