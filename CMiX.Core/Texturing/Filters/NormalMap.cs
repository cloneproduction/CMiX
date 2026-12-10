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
    public partial class NormalMap : TextureFilterBase
    {
        public NormalMap(PrefabService prefabService,
                         GenericValue<Read> read,
                         ModulatableValue<float> strength,
                         ModulatableValue<float> radius,
                         ModulatableValue<float> shape,
                         ModulatableValue<float> flipY,
                         ModulatableValue<float> mip,
                         ModulatableValue<int> levels,
                         Blend blend,
                         Transform2D transform2D,
                         GenericValue<SampleMode> sampleMode,
                         SamplerState samplerState,
                         ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Read = read;
            Levels = levels;
            Bindables = new List<ModulatableValue<float>> { strength, radius, shape, flipY, mip };
            BindableIntegers = new() { Levels };
            Read.Labeled(nameof(Read));
            Strength.Labeled(nameof(Strength));
            Radius.Labeled(nameof(Radius));
            Shape.Labeled(nameof(Shape));
            FlipY.Labeled(nameof(FlipY));
            Mip.Labeled(nameof(Mip));
            Levels.Labeled(nameof(Levels));
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Strength => Bindables[0];
        public ModulatableValue<float> Radius => Bindables[1];
        public ModulatableValue<float> Shape => Bindables[2];
        public ModulatableValue<float> FlipY => Bindables[3];
        public ModulatableValue<float> Mip => Bindables[4];
        public ModulatableValue<int> Levels { get; set; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
