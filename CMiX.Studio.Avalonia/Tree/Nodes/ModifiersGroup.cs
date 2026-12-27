// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

public sealed class ModifiersGroup : TreeGroup
{
    public const string Title = "Modifiers";

    public ModifiersGroup(IControl owner, PrefabManager manager) : base(owner, manager) { }

    public override TreeCategory Category => TreeCategory.Modifier;
}
