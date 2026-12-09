// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blend)]
    public class Feedback : TextureFilterBase
    {
        public Feedback(PrefabService prefabService,
                        ModulatableValue<float> factor,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { factor };
            Factor.Labeled(nameof(Factor));
        }

        public ModulatableValue<float> Factor => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new FeedbackModel { Factor = (ModulatableValueModel<float>)Factor.ToModel() };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (FeedbackModel)model;
            LoadBaseModel(m);
            Factor.FromModel(m.Factor);
        }
    }
}
