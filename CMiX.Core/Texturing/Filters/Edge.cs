// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public class Edge : TextureFilterBase
    {
        public Edge(PrefabService prefabService,
                    ModulatableValue<float> radius,
                    ModulatableValue<float> brightness,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { radius, brightness };
        }

        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<float> Brightness => Bindables[1];

        public override IControlModel ToModel()
        {
            var model = new EdgeModel
            {
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Brightness = (ModulatableValueModel<float>)Brightness.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (EdgeModel)model;
            LoadBaseModel(m);
            Radius.FromModel(m.Radius);
            Brightness.FromModel(m.Brightness);
        }
    }
}
