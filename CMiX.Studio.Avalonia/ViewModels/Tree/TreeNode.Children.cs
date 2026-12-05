// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
{
    // The children of the entry follow the items of the child manager. The groups come after the items.
    public sealed partial class TreeNode
    {
        internal void AddGroups(IControl item)
        {
            foreach (var group in TreeGroup.GroupsOf(item))
                Children.Add(new TreeNode(host, this, null, null, group.Header, group.Manager, group));
        }

        private TreeNode CreateItemNode(IControl item) =>
            new(host, this, ChildManager, item, string.Empty, null, group: null);

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add when host.IsLoading:
                    InsertChildren(e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                    break;
                case NotifyCollectionChangedAction.Add:
                    InsertFreshChildren(e.NewStartingIndex, e.NewItems!.Cast<IControl>());

                    // A new item shows at once. A loaded item opens nothing.
                    for (var holder = this; holder != null; holder = holder.Parent)
                        holder.IsExpanded = true;
                    break;
                case NotifyCollectionChangedAction.Remove:
                    RemoveChildren(e.OldStartingIndex, e.OldItems!.Count);
                    break;
                case NotifyCollectionChangedAction.Move:
                    Children.Move(e.OldStartingIndex, e.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    RemoveChildren(e.OldStartingIndex, e.OldItems!.Count);
                    InsertChildren(e.NewStartingIndex, e.NewItems!.Cast<IControl>());
                    break;
                default:
                    // The groups after the items stay.
                    RemoveChildren(0, Children.Count(child => child.Item != null));
                    InsertChildren(0, ChildManager!.ManagerData.Items);
                    break;
            }

            host.ListChanged();
        }

        private void InsertChildren(int index, IEnumerable<IControl> items)
        {
            foreach (var item in items)
                Children.Insert(index++, CreateItemNode(item));
        }

        private void InsertFreshChildren(int index, IEnumerable<IControl> items)
        {
            foreach (var item in items)
            {
                var node = CreateItemNode(item);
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

        private void OnManagerDataChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ManagerData.SelectedItem))
                return;

            var selected = ChildManager!.ManagerData.SelectedItem;
            var node = Children.FirstOrDefault(child => ReferenceEquals(child.Item, selected));
            if (node != null)
                host.SelectFromModel(node);
        }
    }
}
