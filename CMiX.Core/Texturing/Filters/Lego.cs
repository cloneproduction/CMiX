// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class Lego : TextureFilterBase
    {
        public Lego(PrefabService prefabService,
                    ModulatableValue<float> size,
                    ModulatableValue<float> levels,
                    ModulatableVector2 light,
                    ModulatableValue<float> maskBorder,
                    ModulatableValue<float> hueJitter,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    SamplerState samplerState,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Light = light;
            Bindables = new List<ModulatableValue<float>> { size, levels, maskBorder, hueJitter, light.X, light.Y };
            Size.Labeled(nameof(Size));
            Levels.Labeled(nameof(Levels));
            Light.Labeled(nameof(Light));
            MaskBorder.Labeled(nameof(MaskBorder));
            HueJitter.Labeled(nameof(HueJitter));
        }

        public ModulatableValue<float> Size => Bindables[0];
        public ModulatableValue<float> Levels => Bindables[1];
        public ModulatableVector2 Light { get; }
        public ModulatableValue<float> MaskBorder => Bindables[2];
        public ModulatableValue<float> HueJitter => Bindables[3];

        public override IControlModel ToModel()
        {
            var model = new LegoModel
            {
                Size = (ModulatableValueModel<float>)Size.ToModel(),
                Levels = (ModulatableValueModel<float>)Levels.ToModel(),
                Light = (ModulatableVector2Model)Light.ToModel(),
                MaskBorder = (ModulatableValueModel<float>)MaskBorder.ToModel(),
                HueJitter = (ModulatableValueModel<float>)HueJitter.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (LegoModel)model;
            LoadBaseModel(m);
            Size.FromModel(m.Size);
            Levels.FromModel(m.Levels);
            Light.FromModel(m.Light);
            MaskBorder.FromModel(m.MaskBorder);
            HueJitter.FromModel(m.HueJitter);
        }
    }
}
