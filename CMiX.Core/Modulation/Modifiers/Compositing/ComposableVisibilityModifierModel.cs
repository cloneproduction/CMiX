// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Modulation.Modifiers
{
    public record ComposableVisibilityModifierModel : ItemModel
    {
        public bool IsExpanded { get; set; } = true;
        public ModulatableValueModel<bool> Visible { get; set; } = ModulatableValueModel<bool>.Of(true);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
