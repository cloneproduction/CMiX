// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The children of the entry follow the items of its lists, list after list. The groups come after the items.
public sealed partial class TreeNode
{
    internal void AddGroups(IControl item)
    {
        foreach (var group in TreeGroup.GroupsOf(item))
            Children.Add(new TreeNode(host, this, null, null, group.Header, [group], group));
    }

    private TreeNode CreateItemNode(TreeList list, IControl item) =>
        new(host, this, list, item, string.Empty, [], group: null);

    internal void OnListItemsChanged(TreeList list, NotifyCollectionChangedEventArgs e)
    {
        var start = StartOf(list);
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when host.IsLoading:
                InsertChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                break;
            case NotifyCollectionChangedAction.Add:
                InsertFreshChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());

                // A new item shows at once. A loaded item opens nothing.
                for (var holder = this; holder is not null; holder = holder.Parent)
                    holder.IsExpanded = true;
                break;
            case NotifyCollectionChangedAction.Remove:
                RemoveChildren(start + e.OldStartingIndex, e.OldItems!.Count);
                break;
            case NotifyCollectionChangedAction.Move:
                Children.Move(start + e.OldStartingIndex, start + e.NewStartingIndex);
                break;
            case NotifyCollectionChangedAction.Replace:
                RemoveChildren(start + e.OldStartingIndex, e.OldItems!.Count);
                InsertChildren(list, start + e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                break;
            default:
                // The rows of the other lists and the groups after the items stay.
                RemoveChildren(start, Children.Count(child => ReferenceEquals(child.List, list)));
                InsertChildren(list, start, list.Manager.ManagerData.Items);
                break;
        }

        host.ListChanged();
    }

    // The count of the rows of the lists before this list. It is computed from the children at each event.
    private int StartOf(TreeList list)
    {
        var index = Array.IndexOf(lists, list);
        return Children.Count(child => child.List is not null && Array.IndexOf(lists, child.List) < index);
    }

    private void InsertChildren(TreeList list, int index, IEnumerable<IControl> items)
    {
        foreach (var item in items)
            Children.Insert(index++, CreateItemNode(list, item));
    }

    private void InsertFreshChildren(TreeList list, int index, IEnumerable<IControl> items)
    {
        foreach (var item in items)
        {
            var node = CreateItemNode(list, item);
            node.IsFresh = true;
            Children.Insert(index++, node);
        }
    }

    private void RemoveChildren(int index, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var node = Children[index];
            host.NodeRemoved(node);
            Children.RemoveAt(index);
            node.Dispose();
        }
    }

    internal void OnListSelectedItemChanged(TreeList list)
    {
        var selected = list.Manager.ManagerData.SelectedItem;
        var node = Children.FirstOrDefault(child => ReferenceEquals(child.List, list) && ReferenceEquals(child.Item, selected));
        if (node is not null)
            host.SelectFromModel(node);
    }
}
