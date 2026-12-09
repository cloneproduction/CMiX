// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Camera))]
    public class ZoomModifier : Modifier
    {
        public ZoomModifier(PrefabService prefabService,
                            ModulatorHost modulators,
                            ControlRepository controlRepository,
                            ModulatableValue<float> bindableDistance,
                            ModulatableValue<float> bindableFOV)
            : base(prefabService, modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
            Bindables = new List<ModulatableValue<float>> { bindableDistance, bindableFOV };
            Distance.Labeled(nameof(Distance));
            FOV.Labeled(nameof(FOV));
        }

        public ModulatableValue<float> Distance => Bindables[0];
        public ModulatableValue<float> FOV => Bindables[1];

        public override IControlModel ToModel()
        {
            var model = new ZoomModifierModel
            {
                Distance = (ModulatableValueModel<float>)Distance.ToModel(),
                FOV = (ModulatableValueModel<float>)FOV.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ZoomModifierModel)model;
            LoadBaseModel(m);
            Distance.FromModel(m.Distance);
            FOV.FromModel(m.FOV);
        }
    }
}
