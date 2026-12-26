// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Move;

// One entry of a move: its item and the list that holds the item before the move.
public sealed record TreeMoveMember(IControl Item, PrefabManager From, TreeEntry Entry)
{
    // What the drop does with the item.
    public DropAction Action { get; init; }

    // True when the item stays in its list: the drop wears it or copies it.
    public bool Stays => Action is DropAction.Wear or DropAction.Copy;
}
