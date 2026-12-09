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
    [FilterCategory(FilterCategory.Blur)]
    public partial class Kuwahara : TextureFilterBase
    {
        public Kuwahara(PrefabService prefabService,
                        ModulatableValue<float> radius,
                        ModulatableValue<int> sectors,
                        GenericValue<KuwaharaWeight> weight,
                        ModulatableValue<float> sharpness,
                        ModulatableValue<int> samples,
                        ModulatableValue<float> mip,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Sectors = sectors;
            Weight = weight;
            Samples = samples;
            Bindables = new List<ModulatableValue<float>> { radius, sharpness, mip };
            BindableIntegers = new() { Sectors, Samples };
            Integers = new() { new EnumPin<KuwaharaWeight>(Weight.Labeled(nameof(Weight))) };
            Radius.Labeled(nameof(Radius));
            Sectors.Labeled(nameof(Sectors));
            Sharpness.Labeled(nameof(Sharpness));
            Samples.Labeled(nameof(Samples));
            Mip.Labeled(nameof(Mip));
        }

        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<int> Sectors { get; set; }
        public GenericValue<KuwaharaWeight> Weight { get; set; }
        public ModulatableValue<float> Sharpness => Bindables[1];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip => Bindables[2];

        [ObservableProperty]
        private bool fineIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new KuwaharaModel
            {
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Sectors = (ModulatableValueModel<int>)Sectors.ToModel(),
                Weight = (GenericValueModel<KuwaharaWeight>)Weight.ToModel(),
                Sharpness = (ModulatableValueModel<float>)Sharpness.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (KuwaharaModel)model;
            LoadBaseModel(m);
            Radius.FromModel(m.Radius);
            Sectors.FromModel(m.Sectors);
            Weight.FromModel(m.Weight);
            Sharpness.FromModel(m.Sharpness);
            Samples.FromModel(m.Samples);
            Mip.FromModel(m.Mip);
        }
    }
}
