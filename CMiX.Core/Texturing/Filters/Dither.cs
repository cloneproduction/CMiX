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
    public class Dither : TextureFilterBase
    {
        public Dither(PrefabService prefabService,
                      ModulatableValue<float> threshold,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { threshold };
        }

        public ModulatableValue<float> Threshold => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new DitherModel { Threshold = (ModulatableValueModel<float>)Threshold.ToModel() };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (DitherModel)model;
            LoadBaseModel(m);
            Threshold.FromModel(m.Threshold);
        }
    }
}
