// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree
{
    // The selected node, its origin and the chain of lists it selects. The entries that Ctrl and Shift clicks of the tree add to it.
    public sealed partial class ProjectTree
    {
        private TreeNode? selectedNode;
        private bool selecting;

        public TreeNode? SelectedNode
        {
            get => selectedNode;
            set => Select(value, SelectionOrigin.Pointer);
        }

        public SelectionOrigin Origin { get; private set; } = SelectionOrigin.Program;

        public bool RevealsSelection => Origin is SelectionOrigin.Program or SelectionOrigin.Peer;

        // The origin is set before the change event.
        public void Select(TreeNode? node, SelectionOrigin origin)
        {
            Origin = origin;
            if (!SetProperty(ref selectedNode, node, nameof(SelectedNode)) || node is null || selecting)
                return;

            SelectChain(node);
        }

        // A click moves the cursor also when the entry is already selected.
        public void SelectByClick(TreeNode node)
        {
            Select(node, SelectionOrigin.Pointer);
            CursorNode = node;
        }

        private void SelectChain(TreeNode node)
        {
            var chain = new List<TreeNode>();
            for (var current = node; current is not null; current = current.Parent)
                chain.Insert(0, current);

            selecting = true;
            try
            {
                using (transactions.Begin())
                {
                    foreach (var step in chain)
                        if (step.Owner is not null && step.Item is not null)
                            step.Owner.SelectedItem = step.Item;
                }
            }
            finally
            {
                selecting = false;
            }
        }

        void ITreeNodeOwner.SelectFromModel(TreeNode node)
        {
            if (selecting || ReferenceEquals(selectedNode, node))
                return;

            // The tree cannot tell a local list from a peer, so the origin is Program.
            Origin = SelectionOrigin.Program;
            SetProperty(ref selectedNode, node, nameof(SelectedNode));
        }

        private IReadOnlyList<TreeNode> selectedNodes = Array.Empty<TreeNode>();
        private TreeNode? selectionAnchor;
        private bool isSelectingWithSet;

        // The selected node is always in the list. Every other change of SelectedNode leaves only the selected node.
        public IReadOnlyList<TreeNode> SelectedNodes => selectedNodes;

        // A Ctrl click: the entry joins the selection and becomes the selected node.
        public void AddToSelection(TreeNode node)
        {
            var kept = selectedNodes.Where(other => !ReferenceEquals(other, node)).ToArray();
            SelectWithSetByClick(node, kept.Append(node).ToArray());
        }

        // A Ctrl click on a selected entry. The last entry that joined before it becomes the selected node. The only selected entry stays.
        public void RemoveFromSelection(TreeNode node)
        {
            var kept = selectedNodes.Where(other => !ReferenceEquals(other, node)).ToArray();
            if (!selectedNodes.Contains(node) || kept.Length == 0)
                return;

            SelectWithSetByClick(ReferenceEquals(node, selectedNode) ? kept[^1] : selectedNode!, kept);
            selectionAnchor = node;
        }

        // A Ctrl click on an entry.
        public void AddOrRemoveFromSelection(TreeNode node)
        {
            if (selectedNodes.Contains(node))
                RemoveFromSelection(node);
            else
                AddToSelection(node);
        }

        // A plain press on such an entry waits for the release, so a drag can take every selected entry.
        public bool IsOneOfSeveralSelected(TreeNode node) => selectedNodes.Count > 1 && selectedNodes.Contains(node);

        // The drop selects the moved items. A blocked drop leaves the sources selected, and the result is empty.
        public IReadOnlyList<TreeNode> SelectedNodesOf(IReadOnlyList<object?> items) =>
            selectedNode is { } selected && items.Contains(selected.Item, ReferenceEqualityComparer.Instance)
                ? selectedNodes.Where(node => items.Contains(node.Item, ReferenceEqualityComparer.Instance)).ToArray()
                : Array.Empty<TreeNode>();

        // A Shift click: the shown entries from the anchor to the entry. With no anchor in the shown entries it is a plain click.
        public void SelectRange(TreeNode node, IReadOnlyList<TreeNode> shownEntries)
        {
            var anchor = selectionAnchor ?? selectedNode;
            var from = anchor is null ? -1 : TreeWalk.IndexOf(shownEntries, anchor);
            var to = TreeWalk.IndexOf(shownEntries, node);
            if (from < 0 || to < 0)
            {
                SelectByClick(node);
                return;
            }

            SelectWithSetByClick(node, shownEntries.Skip(Math.Min(from, to)).Take(Math.Abs(to - from) + 1).ToArray());
            selectionAnchor = anchor;
        }

        // After the drop of a block, the moved entries stay selected.
        private void SelectBlock(TreeNode primary, IReadOnlyList<TreeNode> nodes) => SelectWithSet(primary, nodes, SelectionOrigin.Program);

        private void SelectWithSetByClick(TreeNode node, IReadOnlyList<TreeNode> nodes)
        {
            SelectWithSet(node, nodes, SelectionOrigin.Pointer);
            CursorNode = node;
        }

        // The set is shown once: the reset to the selected node only does not run inside the select.
        private void SelectWithSet(TreeNode node, IReadOnlyList<TreeNode> nodes, SelectionOrigin origin)
        {
            isSelectingWithSet = true;
            try
            {
                Select(node, origin);
            }
            finally
            {
                isSelectingWithSet = false;
            }

            ShowSelectedNodes(nodes);
        }

        // The selected node becomes the anchor of the next Shift click, and the only selected entry unless a select with a set runs.
        private void ResetSelectedNodes()
        {
            selectionAnchor = selectedNode;
            if (!isSelectingWithSet)
                ShowSelectedNodes(selectedNode is null ? Array.Empty<TreeNode>() : new[] { selectedNode });
        }

        private void ForgetSelectedUnder(TreeNode removed)
        {
            if (selectedNodes.Any(node => node.IsOrIsUnder(removed)))
                ShowSelectedNodes(selectedNodes.Where(node => !node.IsOrIsUnder(removed)).ToArray());
            if (selectionAnchor is not null && selectionAnchor.IsOrIsUnder(removed))
                selectionAnchor = null;
        }

        private void ShowSelectedNodes(IReadOnlyList<TreeNode> nodes)
        {
            selectedNodes = nodes;
            OnPropertyChanged(nameof(SelectedNodes));
        }
    }
}
