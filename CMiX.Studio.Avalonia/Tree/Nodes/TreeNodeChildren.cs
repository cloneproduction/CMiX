// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// Fills the children of the entry: they follow the items of its lists, list after list.
internal sealed class TreeNodeChildren : IDisposable
{
    private readonly TreeNode node;
    private readonly ITreeNodeOwner host;
    private readonly TreeList[] lists;

    public TreeNodeChildren(TreeNode node, ITreeNodeOwner host, IReadOnlyList<TreeGroup> shownGroups)
    {
        this.node = node;
        this.host = host;

        lists = shownGroups.Select(shown => new TreeList(this, shown)).ToArray();
        foreach (var list in lists)
            InsertChildren(list, node.Children.Count, list.Manager.ManagerData.Items);
    }

    public IReadOnlyList<TreeList> Lists => lists;

    public void Dispose()
    {
        foreach (var list in lists)
            list.Dispose();

        foreach (var child in node.Children)
            child.Dispose();
    }

    internal void OnListItemsChanged(TreeList list, NotifyCollectionChangedEventArgs e)
    {
        var start = StartOf(list);
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when host.IsLoading:
                InsertChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                break;
            case NotifyCollectionChangedAction.Add:
                InsertChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());

                // A new item shows at once. A loaded item opens nothing.
                for (var holder = node; holder is not null; holder = holder.Parent)
                    holder.IsExpanded = true;
                break;
            case NotifyCollectionChangedAction.Remove:
                RemoveChildren(start + e.OldStartingIndex, e.OldItems!.Count);
                break;
            case NotifyCollectionChangedAction.Move:
                node.Children.Move(start + e.OldStartingIndex, start + e.NewStartingIndex);
                break;
            case NotifyCollectionChangedAction.Replace:
                RemoveChildren(start + e.OldStartingIndex, e.OldItems!.Count);
                InsertChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                break;
            default:
                // The rows of the other lists stay.
                RemoveChildren(start, node.Children.Count(child => ReferenceEquals(child.List, list)));
                InsertChildren(list, start, list.Manager.ManagerData.Items);
                break;
        }

        host.ListChanged();
    }

    // The count of the rows of the lists before this list. It is computed from the children at each event.
    private int StartOf(TreeList list)
    {
        var index = Array.IndexOf(lists, list);
        return node.Children.Count(child => child.List is not null && Array.IndexOf(lists, child.List) < index);
    }

    private void InsertChildren(TreeList list, int index, IEnumerable<IControl> items)
    {
        foreach (var item in items)
            node.Children.Insert(index++, CreateItemNode(list, item));
    }

    private void RemoveChildren(int index, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var removed = node.Children[index];
            host.NodeRemoved(removed);
            node.Children.RemoveAt(index);
            removed.Dispose();
        }
    }

    internal void OnListSelectedItemChanged(TreeList list)
    {
        var selected = list.Manager.ManagerData.SelectedItem;
        var selectedNode = node.Children.FirstOrDefault(child => ReferenceEquals(child.List, list) && ReferenceEquals(child.Item, selected));
        if (selectedNode is not null)
            host.SelectFromModel(selectedNode);
    }

    private TreeNode CreateItemNode(TreeList list, IControl item) =>
        new(host, node, list, item, string.Empty, TreeGroup.GroupsOf(item));
}
