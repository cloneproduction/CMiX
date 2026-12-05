// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Layout
{
    // The shown target is the key of the visible card when the target is a group entry that option E hides.
    public sealed record TreeSlot(TreeNode Target, DropPosition Position, ListPlace ListPlace, TreeEntryKey ShownTarget);
}
