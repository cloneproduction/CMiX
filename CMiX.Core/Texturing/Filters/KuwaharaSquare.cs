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
    public class KuwaharaSquare : TextureFilterBase
    {
        public KuwaharaSquare(PrefabService prefabService,
                              ModulatableValue<float> radius,
                              ModulatableValue<int> samples,
                              ModulatableValue<float> mip,
                              Blend blend,
                              Transform2D transform2D,
                              GenericValue<SampleMode> sampleMode,
                              SamplerState samplerState,
                              ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { radius, mip };
            BindableIntegers = new() { Samples };
            Radius.Labeled(nameof(Radius));
            Samples.Labeled(nameof(Samples));
            Mip.Labeled(nameof(Mip));
        }

        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip => Bindables[1];

        public override IControlModel ToModel()
        {
            var model = new KuwaharaSquareModel
            {
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (KuwaharaSquareModel)model;
            LoadBaseModel(m);
            Radius.FromModel(m.Radius);
            Samples.FromModel(m.Samples);
            Mip.FromModel(m.Mip);
        }
    }
}
