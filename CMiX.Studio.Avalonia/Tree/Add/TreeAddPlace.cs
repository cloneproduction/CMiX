// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// One place for a new item. The Owner is the row that holds the list. The Role says which input of a filter the list is, else it is null.
public sealed record TreeAddPlace(ListPlace Place, TreeNode Owner, string? Role, bool IsInNewScene);
