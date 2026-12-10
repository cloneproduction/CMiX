// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class VisibilityModifier : Modifier
    {
        public VisibilityModifier(PrefabService prefabService,
                                  ModulatorHost modulators,
                                  ControlRepository controlRepository,
                                  ModulatableValue<bool> visible)
            : base(prefabService, modulators, controlRepository, new IModulatorBindable[] { visible })
        {
            Visible = visible;
            Visible.Labeled(nameof(Visible));
        }

        public ModulatableValue<bool> Visible { get; }
    }
}
