// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// An entry of the project tree. Item is null for the root and for a source row.
public sealed partial class TreeNode : ObservableObject, IDisposable
{
    private readonly ITreeNodeOwner host;
    private readonly EntryCounts counts;
    private TreeList[] lists;

    internal TreeNode(ITreeNodeOwner host, TreeNode? parent, TreeList? list, IControl? item, string header, IReadOnlyList<TreeGroup> shownGroups)
        : this(host, parent, list, item, header, shownGroups, sourceOf: null)
    {
    }

    private TreeNode(ITreeNodeOwner host, TreeNode? parent, TreeList? list, IControl? item, string header, IReadOnlyList<TreeGroup> shownGroups, IControl? sourceOf)
    {
        this.host = host;
        counts = new EntryCounts(this, parent?.counts);

        // An entry made while the project loads starts collapsed.
        isExpanded = !host.IsLoading;
        Parent = parent;
        List = list;
        Item = item;
        SourceOf = sourceOf;
        this.header = header;
        IconKey = TreeIcons.OfItem(item ?? sourceOf);

        if (item is IPrefab prefab)
        {
            this.header = prefab.Name.Value;
            prefab.Name.PropertyChanged += OnNameChanged;
            isMutedBySolo = host.Visibility.IsMutedBySolo(prefab.ID);
            host.Visibility.Changed += OnVisibilityChanged;
        }

        Category = item is not null ? TreeCategories.Of(item) : sourceOf is not null ? TreeCategories.Of(sourceOf) : null;
        kindLabel = item is not null ? AddableTypes.LabelOf(item.GetType()) : null;

        hiddenSource = (item as IPrefab)?.Hidden ?? ListToHide?.Hidden;
        if (hiddenSource is not null)
            hiddenSource.PropertyChanged += OnHiddenChanged;
        ComposableDepth = ComposableDepthUnder(parent, sourceOf);
        KindDepth = KindDepthUnder(parent, Category);

        var groups = ShowsSourceRow(item) ? shownGroups.Where(group => !IsShownBySourceRow(group)).ToArray() : shownGroups;
        lists = groups.Select(shown => new TreeList(this, shown)).ToArray();
        foreach (var shownList in lists)
            foreach (var child in shownList.Manager.ManagerData.Items)
                Children.Add(CreateItemNode(shownList, child));

        if (ShowsSourceRow(item))
        {
            sourceRow = CreateSourceRow(shownGroups.Where(IsShownBySourceRow).ToArray());
            Children.Add(sourceRow);
        }

        counts.Count();
        counts.WatchAsset();
        counts.WatchModulators();
        Children.CollectionChanged += OnChildrenChanged;
    }

    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e) => counts.RecountAll();

    public TreeNode? Parent { get; }
    public string IconKey { get; }

    public string EntryIconKey => IconKey;

    public IControl? Item { get; }

    // The lists that the Add menu adds to: every list of the item, also the lists of its source row.
    public IReadOnlyList<TreeGroup> GroupsToAddTo()
    {
        if ((Item ?? SourceOf) is { } item)
            return TreeGroup.GroupsOf(item);

        return Lists.Select(shownList => shownList.Group).ToArray();
    }

    public TreeCategory? Category { get; }

    public int ComposableDepth { get; }

    // An entry is one step darker for each change of kind above it.
    public int KindDepth { get; }

    // The depths of an item under the parent. The new scene of a drop uses them before its node exists.
    public static int ComposableDepthUnder(TreeNode? parent, IControl? sourceOf) =>
        parent is null ? 0 : parent.ComposableDepth + (OpensComposableLevel(parent, sourceOf) ? 1 : 0);

    public static int KindDepthUnder(TreeNode? parent, TreeCategory? category) =>
        parent is null ? 0 : parent.KindDepth + (parent.Category is not null && category is not null && parent.Category != category ? 1 : 0);

    public object? InspectorContent => Item ?? SourceOf;
    // The list that holds the item of the entry. Null for the root and for a source row.
    public TreeList? List { get; }

    public PrefabManager? Owner => List?.Manager;

    // True when the list of the item is the stack of a composition or of the project.
    public bool IsInStack
    {
        get
        {
            if (SourceOf is not null)
                return Parent!.IsInStack;

            if (List?.OwnerItem is not IStack stack)
                return false;
            return ReferenceEquals(stack.Stack, Owner);
        }
    }

    public int IndexInOwner
    {
        get
        {
            if (Owner is null || Item is null)
                return -1;
            return Owner.ManagerData.Items.IndexOf(Item);
        }
    }

    // The lists whose items are the children of the entry, in the order of the children.
    public IReadOnlyList<TreeList> Lists => lists;

    public ObservableCollection<TreeNode> Children { get; } = [];

    // The kinds and the missing assets under the entry, for the badges of a closed entry.
    public BadgesState Badges { get; } = new();

    [ObservableProperty]
    private string header;

    [ObservableProperty]
    private bool isExpanded = true;

    // The name box of an entry writes Header. The item takes the new name.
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
        counts.UpdateIsOpen();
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
        counts.UnwatchModulators();

        foreach (var shownList in Lists)
            shownList.Dispose();

        foreach (var child in Children)
            child.Dispose();
    }
}
