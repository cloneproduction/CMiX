// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    public class ModifierModeSelector : ControlBase
    {
        public ModifierModeSelector(PartFactory parts)
        {
            Mode = parts.Value<ModifierMode>();
            Count = parts.Modulatable<int>().Labeled(nameof(Count));
        }

        public GenericValue<ModifierMode> Mode { get; set; }
        public ModulatableValue<int> Count { get; set; }
        public IEnumerable<IModulatorBindable> Bindables => new IModulatorBindable[] { Count };
    }
}
