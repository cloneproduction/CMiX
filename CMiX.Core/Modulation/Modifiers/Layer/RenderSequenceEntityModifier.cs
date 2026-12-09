// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modifiers
{
    [HiddenInMenu]
    [ModifierPanel(typeof(Layer))]
    public class RenderSequenceEntityModifier : Modifier
    {
        public RenderSequenceEntityModifier(PrefabService prefabService,
                                            ModulatorHost modulators,
                                            ControlRepository controlRepository,
                                            GenericValue<EntityType> entityType,
                                            ModulatableValue<float> control)
            : base(prefabService, modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
            EntityType = entityType;
            Bindables = new List<ModulatableValue<float>> { control };
            Control.Labeled(nameof(Control));
        }

        public ModulatableValue<float> Control => Bindables[0];

        public GenericValue<EntityType> EntityType { get; set; }

        public override IControlModel ToModel()
        {
            var model = new RenderSequenceEntityModifierModel
            {
                EntityType = (GenericValueModel<EntityType>)EntityType.ToModel(),
                Control = (ModulatableValueModel<float>)Control.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (RenderSequenceEntityModifierModel)model;
            LoadBaseModel(m);
            Control.FromModel(m.Control);
            EntityType.FromModel(m.EntityType);
        }
    }
}
