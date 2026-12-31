// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// An entry of the project tree. Item is null for the root.
public sealed partial class TreeNode : ObservableObject, IDisposable
{
    private readonly ITreeNodeOwner host;
    private readonly EntryCounts counts;
    private readonly TreeNodeChildren children;

    internal TreeNode(ITreeNodeOwner host, TreeNode? parent, TreeList? list, IControl? item, string header, IReadOnlyList<TreeGroup> shownGroups)
    {
        this.host = host;
        Search = new TreeNodeSearch(this);
        counts = new EntryCounts(this, parent?.counts);

        // An entry made while the project loads starts collapsed.
        isExpanded = !host.IsLoading;
        Parent = parent;
        List = list;
        Item = item;
        this.header = header;
        IconKey = TreeIcons.OfItem(item);

        if (item is IPrefab prefab)
        {
            this.header = prefab.Name.Value;
            prefab.Name.PropertyChanged += OnNameChanged;
        }

        Visibility = new TreeNodeVisibility(this, host.Visibility, counts);
        Category = item is not null ? TreeCategories.Of(item) : null;
        KindDepth = KindDepthUnder(parent, Category);

        children = new TreeNodeChildren(this, host, shownGroups);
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

    public TreeCategory? Category { get; }

    // An entry is one step darker for each change of kind above it.
    public int KindDepth { get; }

    // The depth of an item under the parent. The new scene of a drop uses it before its node exists.
    public static int KindDepthUnder(TreeNode? parent, TreeCategory? category) =>
        parent is null ? 0 : parent.KindDepth + (parent.Category is not null && category is not null && parent.Category != category ? 1 : 0);

    // Header in the language of the application, for a message.
    public string ShownName => ItemNames.Of(Header, Item) ?? string.Empty;

    public object? InspectorContent => Item;

    // The list that holds the item of the entry. Null for the root.
    public TreeList? List { get; }

    public PrefabManager? Owner => List?.Manager;

    // True when the list of the item is the stack of a composition or of the project.
    public bool IsInStack
    {
        get
        {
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
    public IReadOnlyList<TreeList> Lists => children.Lists;

    public ObservableCollection<TreeNode> Children { get; } = [];

    // The kinds and the missing assets under the entry, for the badges of a closed entry.
    public BadgesState Badges { get; } = new();

    public int HiddenCount => counts.HiddenCount;

    public TreeNodeSearch Search { get; }

    public TreeNodeVisibility Visibility { get; }

    [ObservableProperty]
    private string header;

    [ObservableProperty]
    private bool isExpanded = true;

    [ObservableProperty]
    private bool isCursor;

    [ObservableProperty]
    private bool isInspected;

    // A blocked entry takes the kind but refuses the node by a rule. Its tooltip gives the reason.
    private bool hasDropTargetBelow;
    private string? dropBlockReason;

    public bool HasDropTargetBelow { get => hasDropTargetBelow; private set => SetProperty(ref hasDropTargetBelow, value); }

    public string? DropBlockReason
    {
        get => dropBlockReason;
        private set
        {
            if (SetProperty(ref dropBlockReason, value))
                OnPropertyChanged(nameof(Tooltip));
        }
    }

    // What the texture of the entry is for in its owner, for example "Map". Null for an entry of another kind of list.
    public string? Role => (List?.Group as TextureInputsGroup)?.Role;

    // The reason of a refused drop during a drag, else the role of the entry.
    public string? Tooltip => DropBlockReason ?? Role;

    // The name box of an entry writes Header. The item takes the new name.
    partial void OnHeaderChanged(string value)
    {
        if (Item is IPrefab prefab && !SameName(prefab.Name.Value, value))
            prefab.Name.Value = value;

        Search.ForgetSearchNames();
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

    internal void ShowDragLook(DragLook look)
    {
        HasDropTargetBelow = look.HasTargetBelow;
        DropBlockReason = look.BlockReason;
    }

    internal void ClearDragLook() => ShowDragLook(DragLook.None);

    private void OnNameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Value" && Item is IPrefab prefab)
            Header = prefab.Name.Value;
    }

    public void Dispose()
    {
        if (Item is IPrefab prefab)
            prefab.Name.PropertyChanged -= OnNameChanged;

        Visibility.Dispose();
        counts.UnwatchAsset();
        counts.UnwatchModulators();
        children.Dispose();
    }
}
