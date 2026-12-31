// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

public sealed partial class ProjectTree
{
    public IReadOnlyList<TreeNode> VisibleNodes() => TreeWalk.VisibleEntries(Roots);

    // The entries that the active view shows. With no view, every entry under an open entry.
    public IReadOnlyList<TreeEntry> ShownEntries() => Views.ShownEntriesOfActiveView() ?? TreeSnapshot.Of(Roots).VisibleEntries();

    // Null with no search. The selected row can be in another layer than the removed row.
    private TreeNode? NearestMatchBeside(TreeNode removed) => searchActive ? TreeSearch.NearestMatch(removed) : null;

    // The order: the selected rows, the inspector, the cursor, the selected row.
    void ITreeNodeOwner.NodeRemoved(TreeNode node)
    {
        Selection.ForgetSelectedUnder(node);
        Inspector.LeaveRemoved(node);

        if (Selection.CursorNode is not null && Selection.CursorNode.IsOrIsUnder(node))
            Selection.CursorNode = NearestMatchBeside(node) ?? Selection.SelectedRowBeside(node);

        Selection.LeaveRemoved(node);
    }
}
