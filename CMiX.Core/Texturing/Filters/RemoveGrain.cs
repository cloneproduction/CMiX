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
    public class RemoveGrain : TextureFilterBase
    {
        public RemoveGrain(PrefabService prefabService,
                           ModulatableValue<float> mip,
                           ModulatableValue<float> edgeMip,
                           ModulatableValue<float> falloff,
                           ModulatableValue<float> sharpEdges,
                           ModulatableValue<float> balance,
                           Blend blend,
                           Transform2D transform2D,
                           GenericValue<SampleMode> sampleMode,
                           SamplerState samplerState,
                           ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { mip, edgeMip, falloff, sharpEdges, balance };
            Mip.Labeled(nameof(Mip));
            EdgeMip.Labeled(nameof(EdgeMip));
            Falloff.Labeled(nameof(Falloff));
            SharpEdges.Labeled(nameof(SharpEdges));
            Balance.Labeled(nameof(Balance));
        }

        public ModulatableValue<float> Mip => Bindables[0];
        public ModulatableValue<float> EdgeMip => Bindables[1];
        public ModulatableValue<float> Falloff => Bindables[2];
        public ModulatableValue<float> SharpEdges => Bindables[3];
        public ModulatableValue<float> Balance => Bindables[4];

        public override IControlModel ToModel()
        {
            var model = new RemoveGrainModel
            {
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                EdgeMip = (ModulatableValueModel<float>)EdgeMip.ToModel(),
                Falloff = (ModulatableValueModel<float>)Falloff.ToModel(),
                SharpEdges = (ModulatableValueModel<float>)SharpEdges.ToModel(),
                Balance = (ModulatableValueModel<float>)Balance.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (RemoveGrainModel)model;
            LoadBaseModel(m);
            Mip.FromModel(m.Mip);
            EdgeMip.FromModel(m.EdgeMip);
            Falloff.FromModel(m.Falloff);
            SharpEdges.FromModel(m.SharpEdges);
            Balance.FromModel(m.Balance);
        }
    }
}
