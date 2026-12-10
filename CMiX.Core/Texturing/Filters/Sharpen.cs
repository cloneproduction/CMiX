// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Sharpen : TextureFilterBase
    {
        public Sharpen(PrefabService prefabService,
                       ModulatableValue<float> amount,
                       GenericValue<SharpenCombine> combine,
                       ModulatableValue<int> levels,
                       ModulatableValue<float> shape,
                       ModulatableValue<float> radius,
                       ModulatableValue<float> clip,
                       Blend blend,
                       Transform2D transform2D,
                       GenericValue<SampleMode> sampleMode,
                       SamplerState samplerState,
                       ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Combine = combine;
            Levels = levels;
            Bindables = new List<ModulatableValue<float>> { amount, shape, radius, clip };
            BindableIntegers = new() { Levels };
            Combine.Labeled(nameof(Combine));
            Amount.Labeled(nameof(Amount));
            Levels.Labeled(nameof(Levels));
            Shape.Labeled(nameof(Shape));
            Radius.Labeled(nameof(Radius));
            Clip.Labeled(nameof(Clip));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public GenericValue<SharpenCombine> Combine { get; set; }
        public ModulatableValue<int> Levels { get; set; }
        public ModulatableValue<float> Shape => Bindables[1];
        public ModulatableValue<float> Radius => Bindables[2];
        public ModulatableValue<float> Clip => Bindables[3];

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
