// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The look of the entry: the fade of a new entry, the cursor, the drag and the search.
public sealed partial class TreeNode
{
    // An entry that the user added after the load. It fades in.
    public bool IsFresh { get; private set; }

    [ObservableProperty]
    private bool isCursor;

    [ObservableProperty]
    private bool isInspected;

    [ObservableProperty]
    private bool isOnCursorBranch;

    internal static void MarkCursorBranch(TreeNode? cursor)
    {
        for (var parent = cursor?.Parent; parent is not null; parent = parent.Parent)
            parent.IsOnCursorBranch = true;
    }

    internal static void ClearCursorBranch(TreeNode? cursor)
    {
        for (var parent = cursor?.Parent; parent is not null; parent = parent.Parent)
            parent.IsOnCursorBranch = false;
    }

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

    public bool IsDropBlocked => DropBlockReason is not null;

    // What the texture of the entry is for in its owner, for example "Map". Null for an entry of another kind of list.
    public string? Role => (List?.Group as TextureInputsGroup)?.Role;

    // The reason of a refused drop during a drag, else the role of the entry.
    public string? Tooltip => DropBlockReason ?? Role;

    internal void ShowDragLook(DragLook look)
    {
        var wasBlocked = IsDropBlocked;
        HasDropTargetBelow = look.HasTargetBelow;
        DropBlockReason = look.BlockReason;
        if (wasBlocked != IsDropBlocked)
            OnPropertyChanged(nameof(IsDropBlocked));
    }

    internal void ClearDragLook() => ShowDragLook(DragLook.None);

    // What the search reads, with no white space. The first search after a change of the name or of the language reads the names again.
    private string[]? searchNames;

    private bool isSearchMatch;
    private bool hasSearchMatchBelow;

    public bool IsSearchMatch
    {
        get => isSearchMatch;
        private set
        {
            if (SetProperty(ref isSearchMatch, value))
                OnPropertyChanged(nameof(IsSearchParent));
        }
    }

    public bool HasSearchMatchBelow
    {
        get => hasSearchMatchBelow;
        internal set
        {
            if (SetProperty(ref hasSearchMatchBelow, value))
                OnPropertyChanged(nameof(IsSearchParent));
        }
    }

    // True only during a search, because HasSearchMatchBelow is false outside a search.
    public bool IsSearchParent => HasSearchMatchBelow && !IsSearchMatch;

    // The search text that the entry draws in its name, or null when the entry is not a match.
    private string? searchHighlight;

    public string? SearchHighlight { get => searchHighlight; private set => SetProperty(ref searchHighlight, value); }

    internal void ShowSearchLook(string text)
    {
        searchNames ??= ReadSearchNames();
        IsSearchMatch = HoldsText(searchNames, text);
        if (IsSearchMatch)
            SearchHighlight = text;
        else
            SearchHighlight = null;
    }

    internal void ForgetSearchNames() => searchNames = null;

    // The name in the project and the shown name, then the two names of the type as the Add panel shows them, so a renamed
    // item is found by its type. In English they are one or two names.
    private string[] ReadSearchNames()
    {
        var names = new List<string?> { Header, ShownName };
        if (Item is not null)
        {
            names.Add(AddableTypes.LabelOf(Item.GetType()));
            names.Add(AddableTypes.ShownLabelOf(Item.GetType()));
        }

        return names.Select(SearchRules.RemoveWhiteSpace).Distinct().ToArray();
    }

    private static bool HoldsText(string[] names, string text)
    {
        var letters = SearchRules.RemoveWhiteSpace(text);
        foreach (var name in names)
        {
            if (name.Contains(letters, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    internal void ClearSearchLook()
    {
        IsSearchMatch = false;
        HasSearchMatchBelow = false;
        SearchHighlight = null;
    }
}
