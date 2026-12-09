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
    public partial class Blur : TextureFilterBase
    {
        public Blur(PrefabService prefabService,
                    ModulatableValue<float> amount,
                    ModulatableValue<float> radius,
                    ModulatableValue<int> samples,
                    ModulatableValue<float> mip,
                    ModulatableValue<float> reduce,
                    GenericValue<ReduceBy> reduceBy,
                    GenericValue<Read> read,
                    ModulatableValue<float> softness,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    SamplerState samplerState,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Samples = samples;
            ReduceBy = reduceBy;
            Read = read;
            Bindables = new List<ModulatableValue<float>> { amount, radius, mip, reduce, softness };
            BindableIntegers = new() { Samples };
            Integers = new()
            {
                new EnumPin<ReduceBy>(ReduceBy.Labeled(nameof(ReduceBy))),
                new EnumPin<Read>(Read.Labeled(nameof(Read)))
            };
            Amount.Labeled(nameof(Amount));
            Radius.Labeled(nameof(Radius));
            Samples.Labeled(nameof(Samples));
            Mip.Labeled(nameof(Mip));
            Reduce.Labeled(nameof(Reduce));
            Softness.Labeled(nameof(Softness));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Radius => Bindables[1];
        public ModulatableValue<int> Samples { get; set; }
        public ModulatableValue<float> Mip => Bindables[2];
        public ModulatableValue<float> Reduce => Bindables[3];
        public GenericValue<ReduceBy> ReduceBy { get; set; }
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Softness => Bindables[4];

        [ObservableProperty]
        private bool fineIsExpanded;

        [ObservableProperty]
        private bool reduceIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new BlurModel
            {
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Samples = (ModulatableValueModel<int>)Samples.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Reduce = (ModulatableValueModel<float>)Reduce.ToModel(),
                ReduceBy = (GenericValueModel<ReduceBy>)ReduceBy.ToModel(),
                Read = (GenericValueModel<Read>)Read.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BlurModel)model;
            LoadBaseModel(m);
            Amount.FromModel(m.Amount);
            Radius.FromModel(m.Radius);
            Samples.FromModel(m.Samples);
            Mip.FromModel(m.Mip);
            Reduce.FromModel(m.Reduce);
            ReduceBy.FromModel(m.ReduceBy);
            Read.FromModel(m.Read);
            Softness.FromModel(m.Softness);
        }
    }
}
