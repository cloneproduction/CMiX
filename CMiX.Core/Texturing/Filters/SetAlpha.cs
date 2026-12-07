// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class SetAlpha : TextureFilterBase
    {
        public SetAlpha(PrefabService prefabService,
                        GenericValue<bool> invert,
                        GenericValue<bool> keepOriginalAlpha,
                        GenericValue<AlphaChannel> alphaChannel,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Invert = invert;
            KeepOriginalAlpha = keepOriginalAlpha;
            AlphaChannel = alphaChannel;
        }

        public GenericValue<bool> Invert { get; set; }
        public GenericValue<bool> KeepOriginalAlpha { get; set; }
        public GenericValue<AlphaChannel> AlphaChannel { get; set; }

        public override IControlModel ToModel()
        {
            var model = new SetAlphaModel
            {
                Invert = (GenericValueModel<bool>)Invert.ToModel(),
                KeepOriginalAlpha = (GenericValueModel<bool>)KeepOriginalAlpha.ToModel(),
                AlphaChannel = (GenericValueModel<AlphaChannel>)AlphaChannel.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (SetAlphaModel)model;
            LoadBaseModel(m);
            Invert.FromModel(m.Invert);
            KeepOriginalAlpha.FromModel(m.KeepOriginalAlpha);
            AlphaChannel.FromModel(m.AlphaChannel);
        }
    }
}
