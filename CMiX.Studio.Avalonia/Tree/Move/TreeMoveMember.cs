// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // One entry of a move: its item and the list that the item leaves.
    public sealed record TreeMoveMember(IControl Item, PrefabManager From, TreeEntry Entry);
}
