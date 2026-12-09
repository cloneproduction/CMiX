// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public class BarrelBlurChroma : TextureFilterBase
    {
        public BarrelBlurChroma(PrefabService prefabService,
                                ModulatableValue<float> distort,
                                ModulatableValue<int> samples,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { distort };
            BindableIntegers = new() { Samples };
            Distort.Labeled(nameof(Distort));
            Samples.Labeled(nameof(Samples));
        }

        public ModulatableValue<float> Distort => Bindables[0];
        public ModulatableValue<int> Samples { get; set; }

        public override IControlModel ToModel()
        {
            var model = new BarrelBlurChromaModel
            {
                Distort = (ModulatableValueModel<float>)Distort.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BarrelBlurChromaModel)model;
            LoadBaseModel(m);
            Distort.FromModel(m.Distort);
            Samples.FromModel(m.Samples);
        }
    }
}
