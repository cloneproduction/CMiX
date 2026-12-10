// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Modifiers
{
    public class ModifierModeSelector : ControlBase
    {
        public ModifierModeSelector(GenericValue<ModifierMode> mode,
                                    ModulatableValue<int> count)
        {
            Mode = mode;
            Count = count;
            Count.Labeled(nameof(Count));
        }

        public GenericValue<ModifierMode> Mode { get; set; }
        public ModulatableValue<int> Count { get; set; }
        public IEnumerable<IModulatorBindable> Bindables => new IModulatorBindable[] { Count };
    }
}
