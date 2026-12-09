// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Camera))]
    public class OrbitModifier : Modifier
    {
        public OrbitModifier(PrefabService prefabService,
                             ModulatorHost modulators,
                             ControlRepository controlRepository,
                             ModulatableValue<float> bindableYaw,
                             ModulatableValue<float> bindablePitch)
            : base(prefabService, modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
            Bindables = new List<ModulatableValue<float>> { bindableYaw, bindablePitch };
            Yaw.Labeled(nameof(Yaw));
            Pitch.Labeled(nameof(Pitch));
        }

        public ModulatableValue<float> Yaw => Bindables[0];
        public ModulatableValue<float> Pitch => Bindables[1];

        public override IControlModel ToModel()
        {
            var model = new OrbitModifierModel
            {
                Yaw = (ModulatableValueModel<float>)Yaw.ToModel(),
                Pitch = (ModulatableValueModel<float>)Pitch.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (OrbitModifierModel)model;
            LoadBaseModel(m);
            Yaw.FromModel(m.Yaw);
            Pitch.FromModel(m.Pitch);
        }
    }
}
