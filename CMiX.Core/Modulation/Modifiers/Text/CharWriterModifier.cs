// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(TextEntity))]
    public partial class CharWriterModifier : Modifier
    {
        public CharWriterModifier(PrefabService prefabService, ModulatorHost modulators, ControlRepository controlRepository)
            : base(prefabService, modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
        }

        public override IControlModel ToModel()
        {
            var model = new CharWriterModifierModel();
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (CharWriterModifierModel)model;
            LoadBaseModel(m);
        }
    }
}
