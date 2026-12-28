// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

public sealed partial class ProjectTree
{
    public TreeNode? TargetNode => CursorNode ?? selectedNode;

    // It does not select the chain: no undo step and no wire message.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSelectedCommand))]
    private TreeNode? cursorNode;

    partial void OnCursorNodeChanged(TreeNode? oldValue, TreeNode? newValue)
    {
        if (oldValue is not null)
            oldValue.IsCursor = false;
        if (newValue is not null)
            newValue.IsCursor = true;
        TreeNode.ClearCursorBranch(oldValue);
        TreeNode.MarkCursorBranch(newValue);
        OnTargetChanged();
    }

    public IReadOnlyList<TreeNode> VisibleNodes() => TreeWalk.VisibleEntries(Roots);

    // The entries that the active view shows. With no view, every entry under an open entry.
    public IReadOnlyList<TreeEntry> ShownEntries() => Views.ShownEntriesOfActiveView() ?? TreeSnapshot.Of(Roots).VisibleEntries();

    // With no cursor, the cursor goes to the selected node, else to the first root.
    public void EnsureCursor() => CursorNode ??= SelectedNode ?? Roots.FirstOrDefault();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(SelectedNode))
        {
            ResetSelectedNodes();

            // The target can change also when the cursor does not: the selection goes away with no cursor.
            var before = CursorNode;
            CursorNode = selectedNode;
            if (ReferenceEquals(before, CursorNode))
                OnTargetChanged();
        }
    }

    private void OnTargetChanged()
    {
        OnPropertyChanged(nameof(TargetNode));
        RefreshCommands();
    }

    // Tree.Inspect, a middle click and a new item of the tree set it. A selection never moves the inspector.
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

    private bool IsTop(TreeNode? node) => node is null || ReferenceEquals(node, root) || ReferenceEquals(node.Parent, root);

    void ITreeNodeOwner.NodeRemoved(TreeNode node)
    {
        ForgetSelectedUnder(node);
        if (inspectedNode is not null && inspectedNode.IsOrIsUnder(node))
            Inspect(IsTop(node.Parent) ? null : node.Parent);
        if (CursorNode is not null && CursorNode.IsOrIsUnder(node))
            CursorNode = selectedNode is not null && !selectedNode.IsOrIsUnder(node) ? selectedNode : null;

        if (selectedNode is null || !selectedNode.IsOrIsUnder(node))
            return;

        Origin = SelectionOrigin.Program;
        SetProperty(ref selectedNode, IsTop(node.Parent) ? null : node.Parent, nameof(SelectedNode));
    }
}
