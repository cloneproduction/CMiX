// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The stack of a group: its groups, its scenes, its textures and its filters.
public sealed class LayersGroup : TreeGroup
{
    public LayersGroup(Composition composition, PrefabManager manager) : base(composition, manager) { }

    public override TreeCategory Category => TreeCategory.Composable;
}
