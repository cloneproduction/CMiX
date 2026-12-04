// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    // ListRules.CanHold picks the modifiers that the owner can take.
    public sealed class ModifiersGroup : TreeGroup
    {
        public const string Title = "Modifiers";

        public ModifiersGroup(IControl owner, PrefabManager manager) : base(owner, manager) { }

        public override string Header => Title;
        public override string IconKey => TreeIcons.ModifierKey;
        public override TreeCategory Category => TreeCategory.Modifier;
        public override IReadOnlyList<Type> AddableTypes => Tree.Add.AddableTypes.ForOwner(OwnerType);
    }
}
