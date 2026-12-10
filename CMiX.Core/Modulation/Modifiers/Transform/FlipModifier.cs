// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class FlipModifier : Modifier
    {
        public FlipModifier(PrefabService prefabService,
                            ModulatorHost modulators,
                            ControlRepository controlRepository,
                            DirectionXYZ directionXYZ)
            : base(prefabService, modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
            DirectionXYZ = directionXYZ;
        }

        // Not modulatable.
        public DirectionXYZ DirectionXYZ { get; set; }
    }
}
