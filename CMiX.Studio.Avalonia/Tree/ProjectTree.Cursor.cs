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

    // Tree.Inspect, a middle click and a new item of the tree set it. When the shown row goes away, the selected row takes its place.
    // A selection never moves the inspector.
    public TreeNode? InspectedNode
    {
        get => inspectedNode;
        private set
        {
            var old = inspectedNode;
            if (!SetProperty(ref inspectedNode, value))
                return;

            if (old is not null)
                old.IsInspected = false;
            if (value is not null)
                value.IsInspected = true;
            UpdateInspectedUse(value);
        }
    }

    private TreeNode? inspectedNode;

    public void Inspect(TreeNode? node) => InspectedNode = node;

    // True when an undo or a redo removed the shown row. The selection comes back after the remove.
    private bool showsSelectedAfterUndo;

    private void OnUndoChanged() => ShowSelectedAfterUndo();

    private void ShowSelectedAfterUndo()
    {
        if (!showsSelectedAfterUndo)
            return;

        showsSelectedAfterUndo = false;
        Inspect(Selection.SelectedNode);
    }

    // Null with no search. The selected row can be in another layer than the removed row.
    private TreeNode? NearestMatchBeside(TreeNode removed) => searchActive ? TreeSearch.NearestMatch(removed) : null;

    // The order: the selected rows, the inspector, the cursor, the selected row.
    void ITreeNodeOwner.NodeRemoved(TreeNode node)
    {
        Selection.ForgetSelectedUnder(node);
        if (inspectedNode is not null && inspectedNode.IsOrIsUnder(node))
        {
            if (undo.IsApplying)
                showsSelectedAfterUndo = true;
            Inspect(Selection.SelectedRowBeside(node) ?? Selection.ParentRowOf(node));
        }

        if (Selection.CursorNode is not null && Selection.CursorNode.IsOrIsUnder(node))
            Selection.CursorNode = NearestMatchBeside(node) ?? Selection.SelectedRowBeside(node);

        Selection.LeaveRemoved(node);
    }
}
