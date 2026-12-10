// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Modulation.Modulators
{
    public abstract partial class ModulatorBase : ControlBase, IModulator
    {
        protected ModulatorBase(PrefabService prefabService)
        {
            PrefabService = prefabService;
        }

        public PrefabService PrefabService { get; set; }
        public Guid CompositionID { get; set; }

        [ObservableProperty]
        private bool isHovered;

        [ObservableProperty]
        private bool isExpanded = true;

        public abstract IReadOnlyList<IModulatorOutput> Outputs { get; }
    }
}
