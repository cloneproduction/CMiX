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
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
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
            Parent = parent;
            Owner = owner;
            Item = item;
            Group = group;
            this.header = group?.Header ?? header;
            IconKey = group?.IconKey ?? TreeIcons.OfItem(item);

            if (item is IPrefab prefab)
            {
                this.header = prefab.PrefabService.Name.Value;
                prefab.PrefabService.Name.PropertyChanged += OnNameChanged;
                isMutedBySolo = host.Visibility.IsMutedBySolo(prefab.ID);
                host.Visibility.Changed += OnVisibilityChanged;
            }

            Category = item != null ? TreeCategories.Of(item) : group?.Category;
            kindLabel = item != null ? AddableTypes.LabelOf(item.GetType()) : null;

            hiddenSource = HiddenSourceOf(group, item);
            if (hiddenSource != null)
                hiddenSource.PropertyChanged += OnHiddenChanged;
            // A group of composables takes no level of its own, so the colors do not change.
            ComposableDepth = parent == null ? 0 : parent.ComposableDepth + (parent.Category == TreeCategory.Composable && parent.Item != null ? 1 : 0);
            KindDepth = parent == null ? 0 : parent.KindDepth + (parent.Category != null && Category != null && parent.Category != Category ? 1 : 0);

            ChildManager = childManager ?? (group?.Manager);
            if (ChildManager != null)
            {
                foreach (var child in ChildManager.ManagerData.Items)
                    Children.Add(CreateItemNode(child));

                ChildManager.ManagerData.Items.CollectionChanged += OnItemsChanged;
                ChildManager.ManagerData.PropertyChanged += OnManagerDataChanged;
            }

            // The groups come after the items, so the index of an item in its list is its index in the children.
            if (item != null)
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
                if (Group != null)
                    return TreeEntryIcons.GroupKey;

                return IconKey;
            }
        }

        public IControl? Item { get; }
        public TreeGroup? Group { get; }

        public TreeCategory? Category { get; }

        public int ComposableDepth { get; }

        // An entry is one step darker for each change of kind above it.
        public int KindDepth { get; }

        public object? InspectorContent => (object?)Item ?? Group;
        public PrefabManager? Owner { get; }
        public PrefabManager? ChildManager { get; }
        public ObservableCollection<TreeNode> Children { get; } = new();

        public IReadOnlyList<KindCount> KindCounts => counts.KindCounts;

        public bool HasKindCounts => counts.HasKindCounts;

        public const int MaxShownKindCounts = 3;

        public IReadOnlyList<KindCount> ShownKindCounts => counts.ShownKindCounts;

        public int MoreKindsCount => counts.MoreKindsCount;

        public bool HasMoreKinds => MoreKindsCount > 0;

        public string MoreKindsDescription => counts.MoreKindsDescription;

        public IControl? MaskOwner => Item is Composition or Layer ? Item : null;

        public bool ShowsKindCounts => (HasKindCounts || HasHiddenEntries) && !IsExpanded;

        // The missing entry always shows the sign, so the sign shows at every level down to the file.
        public bool ShowsMissingSign => HasMissingAssets && (IsMissingAsset || !IsExpanded);

        public bool ShowsBadges => ShowsKindCounts || ShowsMissingSign;

        public bool IsMissingAsset => counts.IsMissingAsset;

        public int MissingCount => counts.MissingCount;

        public bool HasMissingAssets => counts.HasMissingAssets;

        internal void RaiseKindCountsChanged()
        {
            OnPropertyChanged(nameof(KindCounts));
            OnPropertyChanged(nameof(HasKindCounts));
            OnPropertyChanged(nameof(ShownKindCounts));
            OnPropertyChanged(nameof(MoreKindsCount));
            OnPropertyChanged(nameof(HasMoreKinds));
            OnPropertyChanged(nameof(MoreKindsDescription));
            OnPropertyChanged(nameof(ShowsKindCounts));
            OnPropertyChanged(nameof(ShowsBadges));
        }

        internal void RaiseMissingCountChanged()
        {
            OnPropertyChanged(nameof(MissingCount));
            OnPropertyChanged(nameof(HasMissingAssets));
            OnPropertyChanged(nameof(ShowsMissingSign));
            OnPropertyChanged(nameof(ShowsBadges));
        }

        [ObservableProperty]
        private string header;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowsKindCounts))]
        [NotifyPropertyChangedFor(nameof(ShowsMissingSign))]
        [NotifyPropertyChangedFor(nameof(ShowsBadges))]
        private bool isExpanded = true;

        // The name box of an entry writes Header. An item takes the new name, a group keeps its header.
        partial void OnHeaderChanged(string value)
        {
            if (Item is IPrefab prefab && !SameName(prefab.PrefabService.Name.Value, value))
                prefab.PrefabService.Name.Value = value;

            host.RefreshSearch();
        }

        // A null name and an empty header are the same name.
        private static bool SameName(string? name, string? header)
        {
            if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(header))
                return true;
            return name == header;
        }

        partial void OnIsExpandedChanged(bool value) => host.EntryExpandedChanged(this);

        public void ToggleExpand() => IsExpanded = !IsExpanded;

        public bool IsOrIsUnder(TreeNode node)
        {
            for (var current = this; current != null; current = current.Parent)
                if (ReferenceEquals(current, node))
                    return true;
            return false;
        }

        private void OnNameChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Value" && Item is IPrefab prefab)
                Header = prefab.PrefabService.Name.Value;
        }

        public void Dispose()
        {
            if (Item is IPrefab prefab)
            {
                prefab.PrefabService.Name.PropertyChanged -= OnNameChanged;
                host.Visibility.Changed -= OnVisibilityChanged;
            }

            if (hiddenSource != null)
                hiddenSource.PropertyChanged -= OnHiddenChanged;

            counts.UnwatchAsset();

            if (ChildManager != null)
            {
                ChildManager.ManagerData.Items.CollectionChanged -= OnItemsChanged;
                ChildManager.ManagerData.PropertyChanged -= OnManagerDataChanged;
            }

            foreach (var child in Children)
                child.Dispose();
        }
    }
}
