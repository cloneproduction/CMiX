// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

public static class TreeWalk
{
    public static IReadOnlyList<TreeNode> AllEntries(IEnumerable<TreeNode> roots)
    {
        var entries = new List<TreeNode>();
        CollectAllEntries(roots, entries);
        return entries;
    }

    private static void CollectAllEntries(IEnumerable<TreeNode> nodes, List<TreeNode> entries)
    {
        foreach (var node in nodes)
        {
            entries.Add(node);
            CollectAllEntries(node.Children, entries);
        }
    }

    public static IReadOnlyList<TreeNode> VisibleEntries(IEnumerable<TreeNode> roots)
    {
        var entries = new List<TreeNode>();
        CollectVisibleEntries(roots, entries);
        return entries;
    }

    private static void CollectVisibleEntries(IEnumerable<TreeNode> nodes, List<TreeNode> entries)
    {
        foreach (var node in nodes)
        {
            entries.Add(node);
            if (node.IsExpanded)
                CollectVisibleEntries(node.Children, entries);
        }
    }

    // The hidden root of the tree has no parent. It is not one of the parents.
    public static IEnumerable<TreeNode> ParentsOf(TreeNode node)
    {
        for (var parent = node.Parent; parent?.Parent is not null; parent = parent.Parent)
            yield return parent;
    }

    // The entry, or its nearest parent that is still in the tree when the entry or a parent was removed.
    public static TreeNode NearestInTree(TreeNode node)
    {
        var nearest = node;
        for (var current = node; current.Parent is { } parent; current = parent)
        {
            if (!parent.Children.Contains(current))
                nearest = parent;
        }

        return nearest;
    }

    public static bool IsInTree(TreeNode node) => ReferenceEquals(NearestInTree(node), node);

    public static int DepthOf(TreeNode node) => ParentsOf(node).Count();

    public static TreeNode? FindNode(IEnumerable<TreeNode> roots, Func<TreeNode, bool> match)
    {
        foreach (var node in roots)
        {
            if (match(node))
                return node;

            if (FindNode(node.Children, match) is { } found)
                return found;
        }

        return null;
    }

    public static int IndexOf(IReadOnlyList<TreeNode> entries, TreeNode node)
    {
        for (var i = 0; i < entries.Count; i++)
            if (ReferenceEquals(entries[i], node))
                return i;

        return -1;
    }
}
