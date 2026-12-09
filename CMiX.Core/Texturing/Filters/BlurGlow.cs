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
    public class BlurGlow : TextureFilterBase
    {
        public BlurGlow(PrefabService prefabService,
                        ModulatableValue<float> amount,
                        ModulatableValue<float> mip,
                        ModulatableValue<float> shape,
                        ModulatableValue<float> brightness,
                        ModulatableValue<float> glowAlpha,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { amount, mip, shape, brightness, glowAlpha };
            Amount.Labeled(nameof(Amount));
            Mip.Labeled(nameof(Mip));
            Shape.Labeled(nameof(Shape));
            Brightness.Labeled(nameof(Brightness));
            GlowAlpha.Labeled(nameof(GlowAlpha));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Mip => Bindables[1];
        public ModulatableValue<float> Shape => Bindables[2];
        public ModulatableValue<float> Brightness => Bindables[3];
        public ModulatableValue<float> GlowAlpha => Bindables[4];

        public override IControlModel ToModel()
        {
            var model = new BlurGlowModel
            {
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Shape = (ModulatableValueModel<float>)Shape.ToModel(),
                Brightness = (ModulatableValueModel<float>)Brightness.ToModel(),
                GlowAlpha = (ModulatableValueModel<float>)GlowAlpha.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BlurGlowModel)model;
            LoadBaseModel(m);
            Amount.FromModel(m.Amount);
            Mip.FromModel(m.Mip);
            Shape.FromModel(m.Shape);
            Brightness.FromModel(m.Brightness);
            GlowAlpha.FromModel(m.GlowAlpha);
        }
    }
}
