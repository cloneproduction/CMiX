// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The marks of the search on an entry.
public sealed class TreeNodeSearch : ObservableObject
{
    private readonly TreeNode node;

    // What the search reads, with no white space. The first search after a change of the name or of the language reads the names again.
    private string[]? searchNames;

    private bool isSearchMatch;
    private bool hasSearchMatchBelow;
    private string? searchHighlight;

    internal TreeNodeSearch(TreeNode node) => this.node = node;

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

    internal void ClearSearchLook()
    {
        IsSearchMatch = false;
        HasSearchMatchBelow = false;
        SearchHighlight = null;
    }

    internal void ForgetSearchNames() => searchNames = null;

    // The name in the project and the shown name, then the two names of the type as the Add panel shows them, so a renamed
    // item is found by its type. In English they are one or two names.
    private string[] ReadSearchNames()
    {
        var names = new List<string?> { node.Header, node.ShownName };
        if (node.Item is not null)
        {
            names.Add(AddableTypes.LabelOf(node.Item.GetType()));
            names.Add(AddableTypes.ShownLabelOf(node.Item.GetType()));
        }

        return names.Select(SearchRules.LettersOf).Distinct().ToArray();
    }

    private static bool HoldsText(string[] names, string text)
    {
        var letters = SearchRules.LettersOf(text);
        foreach (var name in names)
        {
            if (name.Contains(letters, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
