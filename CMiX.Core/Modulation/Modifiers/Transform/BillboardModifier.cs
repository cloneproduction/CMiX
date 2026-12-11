// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Modulation.Modifiers
{
    [HiddenInMenu]
    [ModifierPanel(typeof(Entity))]
    public partial class BillboardModifier : Item, IModifier
    {
        public BillboardModifier()
        {
            isExpanded = true;
        }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
