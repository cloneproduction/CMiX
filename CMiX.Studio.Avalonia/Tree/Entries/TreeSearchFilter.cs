// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Entries;

// Which entries the view shows and which it shows open: the toggles of the view, and the search.
public sealed class TreeSearchFilter
{
    private readonly bool showsOnlyMatches;

    // Null shows every kind of row.
    private readonly TreeViewSettings? toggles;

    private TreeSearchFilter(bool showsOnlyMatches, TreeViewSettings? toggles)
    {
        this.showsOnlyMatches = showsOnlyMatches;
        this.toggles = toggles;
    }

    public static TreeSearchFilter None { get; } = new(false, null);

    public static TreeSearchFilter Matches { get; } = new(true, null);

    public static TreeSearchFilter Of(TreeViewSettings? toggles) => new(false, toggles);

    public static TreeSearchFilter MatchesOf(TreeViewSettings? toggles) => new(true, toggles);

    public static TreeSearchFilter For(TreeViewSettings? toggles, bool isSearchActive)
    {
        if (isSearchActive)
            return MatchesOf(toggles);

        return Of(toggles);
    }

    // A row that a toggle hides takes the rows under it with it.
    public bool Shows(TreeNode node)
    {
        if (toggles is not null && !IsShownBy(toggles, node))
            return false;

        if (!showsOnlyMatches)
            return true;

        return node.Search.IsSearchMatch || node.Search.HasSearchMatchBelow;
    }

    // A match keeps its own open state.
    public bool ShowsOpen(TreeNode node) => node.Search.HasSearchMatchBelow || node.IsExpanded;

    private static bool IsShownBy(TreeViewSettings toggles, TreeNode node)
    {
        if (toggles.ShowsVisibleOnly && (node.Visibility.IsHidden || node.Visibility.IsMutedBySolo))
            return false;

        return IsKindShownBy(toggles, node.Category);
    }

    // False when a toggle hides every row of the kind.
    public bool ShowsKind(TreeCategory category) => toggles is null || IsKindShownBy(toggles, category);

    private static bool IsKindShownBy(TreeViewSettings toggles, TreeCategory? category)
    {
        return category switch
        {
            TreeCategory.Filter => toggles.ShowsFilters,
            TreeCategory.Entity => toggles.ShowsEntities,
            TreeCategory.Camera => toggles.ShowsCameras,
            TreeCategory.Light => toggles.ShowsLights,
            TreeCategory.Modifier => toggles.ShowsModifiers,
            _ => true
        };
    }
}
