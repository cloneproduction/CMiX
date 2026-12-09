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
    public class Anaglyph : TextureFilterBase
    {
        public Anaglyph(PrefabService prefabService,
                        ModulatableValue<float> shift,
                        ModulatableValue<float> neutral,
                        GenericValue<Read> depthRead,
                        ModulatableValue<float> mip,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            DepthRead = depthRead;
            Bindables = new List<ModulatableValue<float>> { shift, neutral, mip };
            Integers = new() { new EnumPin<Read>(DepthRead.Labeled(nameof(DepthRead))) };
            Shift.Labeled(nameof(Shift));
            Neutral.Labeled(nameof(Neutral));
            Mip.Labeled(nameof(Mip));
        }

        public ModulatableValue<float> Shift => Bindables[0];
        public ModulatableValue<float> Neutral => Bindables[1];
        public GenericValue<Read> DepthRead { get; set; }
        public ModulatableValue<float> Mip => Bindables[2];

        public override IControlModel ToModel()
        {
            var model = new AnaglyphModel
            {
                Shift = (ModulatableValueModel<float>)Shift.ToModel(),
                Neutral = (ModulatableValueModel<float>)Neutral.ToModel(),
                DepthRead = (GenericValueModel<Read>)DepthRead.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (AnaglyphModel)model;
            LoadBaseModel(m);
            Shift.FromModel(m.Shift);
            Neutral.FromModel(m.Neutral);
            DepthRead.FromModel(m.DepthRead);
            Mip.FromModel(m.Mip);
        }
    }
}
