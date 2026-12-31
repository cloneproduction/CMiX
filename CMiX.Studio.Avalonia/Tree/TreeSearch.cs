// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

// The text of the search and its matches. The search marks the entries and never changes IsExpanded: the filter of the view shows the
// parents of the matches open.
public sealed class TreeSearch : ObservableObject
{
    private readonly Func<IReadOnlyList<TreeNode>> roots;
    private readonly Func<bool> isDragging;

    private string searchText = string.Empty;

    // The root is made after the search, so the roots are read later.
    public TreeSearch(Func<IReadOnlyList<TreeNode>> roots, Func<bool> isDragging)
    {
        this.roots = roots;
        this.isDragging = isDragging;
    }

    // Runs when the search starts or ends, after its property changes and before the matches change.
    internal event Action? ActiveChanged;

    // A new text of an active search changed the matches.
    internal event Action? MatchesOfTextChanged;

    // Runs after the matches are cleared.
    internal event Action? SearchEnded;

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
                ShowSearchOfText();
        }
    }

    public bool IsSearchActive { get; private set; }

    public IReadOnlyList<TreeNode> SearchMatches { get; private set; } = [];

    public int SearchMatchCount => SearchMatches.Count;

    public bool HasNoSearchMatch => IsSearchActive && SearchMatches.Count == 0;

    public void ClearSearchText()
    {
        if (!IsSearchActive || isDragging())
            return;

        SearchText = string.Empty;
    }

    internal void ClearSearchThatHides(TreeNode row)
    {
        if (!TreeSearchFilter.Matches.Shows(row))
            ClearSearchText();
    }

    // Returns true when the matches changed.
    internal bool Refresh()
    {
        var text = searchText.Trim();
        var wasActive = IsSearchActive;
        IsSearchActive = text.Length > 0;
        if (IsSearchActive != wasActive)
        {
            OnPropertyChanged(nameof(IsSearchActive));
            OnPropertyChanged(nameof(HasNoSearchMatch));
            ActiveChanged?.Invoke();
        }

        if (!IsSearchActive && !wasActive)
            return false;

        return RefreshMatches(text);
    }

    // The names of the entries are in a new language. Returns true when the matches of an active search changed.
    internal bool RefreshNames()
    {
        foreach (var node in TreeWalk.AllEntries(roots()))
            node.Search.ForgetSearchNames();

        return IsSearchActive && RefreshMatches(searchText.Trim());
    }

    // A search that found nothing is still active, so its end must run.
    private void ShowSearchOfText()
    {
        var wasActive = IsSearchActive;
        var matchesChanged = Refresh();
        if (matchesChanged && IsSearchActive)
            MatchesOfTextChanged?.Invoke();
        if (wasActive && !IsSearchActive)
            SearchEnded?.Invoke();
    }

    // Returns true when the matches changed.
    private bool RefreshMatches(string text)
    {
        var found = text.Length == 0 ? ClearLooks(roots()) : ShowLooks(text, roots());
        if (found.SequenceEqual(SearchMatches))
            return false;

        var countBefore = SearchMatches.Count;
        SearchMatches = found;
        OnPropertyChanged(nameof(SearchMatches));
        if (SearchMatches.Count != countBefore)
        {
            OnPropertyChanged(nameof(SearchMatchCount));
            OnPropertyChanged(nameof(HasNoSearchMatch));
        }

        return true;
    }

    private static List<TreeNode> ClearLooks(IEnumerable<TreeNode> roots)
    {
        foreach (var node in TreeWalk.AllEntries(roots))
            node.Search.ClearSearchLook();
        return [];
    }

    private static List<TreeNode> ShowLooks(string text, IEnumerable<TreeNode> roots)
    {
        var found = new List<TreeNode>();
        ShowLooksOf(text, roots, found);
        return found;
    }

    // Adds the matches in tree order and returns true when a node of the list or a node below it matches.
    private static bool ShowLooksOf(string text, IEnumerable<TreeNode> nodes, List<TreeNode> found)
    {
        var hasMatch = false;
        foreach (var node in nodes)
        {
            var index = found.Count;
            node.Search.HasSearchMatchBelow = ShowLooksOf(text, node.Children, found);

            node.Search.ShowSearchLook(text);

            if (node.Search.IsSearchMatch)
                found.Insert(index, node);

            if (node.Search.IsSearchMatch || node.Search.HasSearchMatchBelow)
                hasMatch = true;
        }

        return hasMatch;
    }

    // The nearest match that is not the entry or under it. A match under the same parent comes before a match under a higher parent.
    public static TreeNode? NearestMatch(TreeNode node)
    {
        for (var parent = node.Parent; parent is not null; parent = parent.Parent)
        {
            var entries = TreeWalk.AllEntries(parent.Children);
            var place = TreeWalk.IndexOf(entries, node);
            var nearest = entries.Index()
                .Where(entry => entry.Item.Search.IsSearchMatch && !entry.Item.IsOrIsUnder(node))
                .OrderBy(entry => Math.Abs(entry.Index - place))
                .Select(entry => entry.Item)
                .FirstOrDefault();
            if (nearest is not null)
                return nearest;
        }

        return null;
    }

    public TreeNode? MoveToMatch(TreeNode? cursor, int step)
    {
        var count = SearchMatches.Count;
        if (count == 0 || step == 0)
            return null;

        var index = cursor is null ? -1 : TreeWalk.IndexOf(SearchMatches, cursor);
        var next = index < 0 ? (step > 0 ? 0 : count - 1) : ((index + step) % count + count) % count;
        return SearchMatches[next];
    }
}
