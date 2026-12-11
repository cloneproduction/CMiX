// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public partial class Kuwahara : TextureFilterBase
    {
        public Kuwahara(PartFactory parts) : base(parts)
        {
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Sectors = parts.Modulatable<int>().Labeled(nameof(Sectors));
            Weight = parts.Value<KuwaharaWeight>().Labeled(nameof(Weight));
            Sharpness = parts.Modulatable<float>().Labeled(nameof(Sharpness));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));

            // The order of the shader pins.
            Bindables = new() { Radius, Sharpness, Mip };
            BindableIntegers = new() { Sectors, Samples };
        }

        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<int> Sectors { get; set; }
        public GenericValue<KuwaharaWeight> Weight { get; set; }
        public ModulatableValue<float> Sharpness { get; }
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip { get; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
