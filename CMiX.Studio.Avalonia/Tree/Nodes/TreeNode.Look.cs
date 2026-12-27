// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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

    // The type name as the Add panel shows it, so a renamed item is found by its type.
    private readonly string? kindLabel;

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
        IsSearchMatch = SearchRules.MatchIn(text, Header).IsFound || SearchRules.Matches(text, kindLabel);
        if (IsSearchMatch)
            SearchHighlight = text;
        else
            SearchHighlight = null;
    }

    internal void ClearSearchLook()
    {
        IsSearchMatch = false;
        HasSearchMatchBelow = false;
        SearchHighlight = null;
    }
}
