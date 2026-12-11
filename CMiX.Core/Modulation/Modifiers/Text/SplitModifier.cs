// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(TextEntity))]
    public partial class SplitModifier : Item, IModifier
    {
        public SplitModifier(PartFactory parts)
        {
            Separator = parts.Value<string>();
            Type = parts.Value<SplitType>();
        }

        public GenericValue<string> Separator { get; set; }
        public GenericValue<SplitType> Type { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
