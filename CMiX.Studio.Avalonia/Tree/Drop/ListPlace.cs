// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public readonly record struct ListPlace(PrefabManager List, int Index)
{
    public DropAction Action { get; init; }

    // True when the item stays in the list that it is in.
    public bool KeepsTheSource => Action is DropAction.Wear or DropAction.Copy;
}
