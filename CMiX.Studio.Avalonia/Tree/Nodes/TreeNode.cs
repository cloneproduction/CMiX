// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    // An entry of the project tree. Item is null for a group entry.
    public sealed partial class TreeNode : ObservableObject, IDisposable
    {
        private readonly ITreeNodeOwner host;
        private readonly EntryCounts counts;

        internal TreeNode(ITreeNodeOwner host, TreeNode? parent, PrefabManager? owner, IControl? item, string header, PrefabManager? childManager, TreeGroup? group)
        {
            this.host = host;
            counts = new EntryCounts(this, parent?.counts);

            // An entry made while the project loads starts collapsed.
            isExpanded = !host.IsLoading;
            Badges.IsOpen = isExpanded;
            Parent = parent;
            Owner = owner;
            Item = item;
            Group = group;
            this.header = group?.Header ?? header;
            IconKey = group?.IconKey ?? TreeIcons.OfItem(item);

            if (item is IPrefab prefab)
            {
                this.header = prefab.Name.Value;
                prefab.Name.PropertyChanged += OnNameChanged;
                isMutedBySolo = host.Visibility.IsMutedBySolo(prefab.ID);
                host.Visibility.Changed += OnVisibilityChanged;
            }

            Category = item is not null ? TreeCategories.Of(item) : group?.Category;
            kindLabel = item is not null ? AddableTypes.LabelOf(item.GetType()) : null;

            hiddenSource = HiddenSourceOf(group, item);
            if (hiddenSource is not null)
                hiddenSource.PropertyChanged += OnHiddenChanged;
            // A group of composables takes no level of its own, so the colors do not change.
            ComposableDepth = parent is null ? 0 : parent.ComposableDepth + (parent.Category == TreeCategory.Composable && parent.Item is not null ? 1 : 0);
            KindDepth = parent is null ? 0 : parent.KindDepth + (parent.Category is not null && Category is not null && parent.Category != Category ? 1 : 0);

            ChildManager = childManager ?? (group?.Manager);
            if (ChildManager is not null)
            {
                foreach (var child in ChildManager.ManagerData.Items)
                    Children.Add(CreateItemNode(child));

                ChildManager.ManagerData.Items.CollectionChanged += OnItemsChanged;
                ChildManager.ManagerData.PropertyChanged += OnManagerDataChanged;
            }

            // The groups come after the items, so the index of an item in its list is its index in the children.
            if (item is not null)
                AddGroups(item);

            counts.Count();
            counts.WatchAsset();
            Children.CollectionChanged += OnChildrenChanged;
        }

        private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e) => counts.RecountAll();

        public TreeNode? Parent { get; }
        public string IconKey { get; }

        // The icon of the entry of the node in the tree: a group shows the folder.
        public string EntryIconKey
        {
            get
            {
                if (Group is not null)
                    return TreeEntryIcons.GroupKey;

                return IconKey;
            }
        }

        public IControl? Item { get; }
        public TreeGroup? Group { get; }

        // The groups of the item for an item entry, the group itself for a group entry.
        public IReadOnlyList<TreeGroup> GroupsToAddTo()
        {
            if (Item is not null)
                return TreeGroup.GroupsOf(Item);

            if (Group is not null)
                return new[] { Group };

            return Array.Empty<TreeGroup>();
        }

        public TreeCategory? Category { get; }

        public int ComposableDepth { get; }

        // An entry is one step darker for each change of kind above it.
        public int KindDepth { get; }

        public object? InspectorContent => (object?)Item ?? Group;
        public PrefabManager? Owner { get; }

        public int IndexInOwner
        {
            get
            {
                if (Owner is null || Item is null)
                    return -1;
                return Owner.ManagerData.Items.IndexOf(Item);
            }
        }

        public PrefabManager? ChildManager { get; }
        public ObservableCollection<TreeNode> Children { get; } = new();

        // The kinds and the missing assets under the entry, for the badges of a closed entry.
        public BadgesState Badges { get; } = new();

        [ObservableProperty]
        private string header;

        [ObservableProperty]
        private bool isExpanded = true;

        // The name box of an entry writes Header. An item takes the new name, a group keeps its header.
        partial void OnHeaderChanged(string value)
        {
            if (Item is IPrefab prefab && !SameName(prefab.Name.Value, value))
                prefab.Name.Value = value;

            host.RefreshSearch();
        }

        // A null name and an empty header are the same name.
        private static bool SameName(string? name, string? header)
        {
            if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(header))
                return true;
            return name == header;
        }

        partial void OnIsExpandedChanged(bool value)
        {
            Badges.IsOpen = value;
            host.EntryExpandedChanged(this);
        }

        public void ToggleExpand() => IsExpanded = !IsExpanded;

        public bool IsOrIsUnder(TreeNode node)
        {
            for (var current = this; current is not null; current = current.Parent)
                if (ReferenceEquals(current, node))
                    return true;
            return false;
        }

        private void OnNameChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Value" && Item is IPrefab prefab)
                Header = prefab.Name.Value;
        }

        public void Dispose()
        {
            if (Item is IPrefab prefab)
            {
                prefab.Name.PropertyChanged -= OnNameChanged;
                host.Visibility.Changed -= OnVisibilityChanged;
            }

            if (hiddenSource is not null)
                hiddenSource.PropertyChanged -= OnHiddenChanged;

            counts.UnwatchAsset();

            if (ChildManager is not null)
            {
                ChildManager.ManagerData.Items.CollectionChanged -= OnItemsChanged;
                ChildManager.ManagerData.PropertyChanged -= OnManagerDataChanged;
            }

            foreach (var child in Children)
                child.Dispose();
        }
    }
}
