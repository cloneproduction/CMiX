// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree;

public sealed partial class ProjectTree
{
    private string searchText = string.Empty;

    private bool searchActive;

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
                ShowSearchOfText();
        }
    }

    public bool IsSearchActive => searchActive;

    public IReadOnlyList<TreeNode> SearchMatches => search.Matches;

    public int SearchMatchCount => search.Matches.Count;

    public bool HasNoSearchMatch => searchActive && search.Matches.Count == 0;

    public void ClearSearchText()
    {
        if (!IsSearchActive || IsDragging)
            return;

        SearchText = string.Empty;
    }

    private void ClearSearchThatHides(TreeNode row)
    {
        if (!TreeSearchFilter.Matches.Shows(row))
            ClearSearchText();
    }

    [RelayCommand]
    public void LeaveSearch()
    {
        if (IsDragging)
            Views.CancelDrag();
        else if (SearchText.Length > 0)
            SearchText = string.Empty;
        else
            FocusTree();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToNextMatch()
    {
        if (!IsDragging)
            MoveCursorTo(search.MoveToMatch(Selection.CursorNode, 1));
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToPreviousMatch()
    {
        if (!IsDragging)
            MoveCursorTo(search.MoveToMatch(Selection.CursorNode, -1));
    }

    private bool CanRunSearchKey() => !IsDragging;

    private void MoveCursorTo(TreeNode? match)
    {
        if (match is null)
            return;

        Selection.CursorNode = match;
        Views.ActiveView()?.RevealEntry(match);
    }

    // A search that found nothing is still active, so its end must run.
    private void ShowSearchOfText()
    {
        var wasActive = searchActive;
        var matchesChanged = RefreshSearch();
        if (matchesChanged && searchActive)
            MoveCursorTo(search.Matches.FirstOrDefault());
        if (wasActive && !searchActive)
            KeepTargetsInView();
    }

    // A list or a name changed.
    private void RefreshSearchAfterEdit()
    {
        RefreshSearch();
        if (searchActive)
            KeepCursorShown();
    }

    // The cursor stays on an entry that the search shows. Else it goes to the nearest match. With no match it stays.
    private void KeepCursorShown()
    {
        if (Selection.CursorNode is null)
            MoveCursorTo(search.Matches.FirstOrDefault());
        else if (!TreeSearchFilter.Matches.Shows(Selection.CursorNode))
            MoveCursorTo(TreeSearch.NearestMatch(Selection.CursorNode));
    }

    // Returns true when the matches changed.
    private bool RefreshSearch()
    {
        var text = searchText.Trim();
        var wasActive = searchActive;
        searchActive = text.Length > 0;
        if (searchActive != wasActive)
        {
            OnPropertyChanged(nameof(IsSearchActive));
            OnPropertyChanged(nameof(HasNoSearchMatch));
            ClearSearchCommand.NotifyCanExecuteChanged();
        }

        if (!searchActive && !wasActive)
            return false;

        return RefreshMatches(text);
    }

    // Returns true when the matches changed.
    private bool RefreshMatches(string text)
    {
        var countBefore = search.Matches.Count;
        if (!search.Refresh(text, Roots))
            return false;

        OnPropertyChanged(nameof(SearchMatches));
        if (search.Matches.Count != countBefore)
        {
            OnPropertyChanged(nameof(SearchMatchCount));
            OnPropertyChanged(nameof(HasNoSearchMatch));
        }

        return true;
    }

    // The cursor stays on its entry when the entry still matches.
    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var node in TreeWalk.AllEntries(Roots))
            node.ForgetSearchNames();

        if (!searchActive || !RefreshMatches(searchText.Trim()))
            return;

        if (Selection.CursorNode is { IsSearchMatch: true } cursor)
            MoveCursorTo(cursor);
        else
            KeepCursorShown();
    }

    // The own open state shows again: the parents of the selected entry and of the cursor entry open, and the view shows the cursor entry.
    private void KeepTargetsInView()
    {
        if (Selection.SelectedNode is not null)
            openState.OpenParents(Selection.SelectedNode);
        if (Selection.CursorNode is not { } cursor)
            return;

        openState.OpenParents(cursor);
        Views.ActiveView()?.RevealEntry(cursor);
    }

    // An entry that closes over the cursor gives the cursor to the highest closed parent, so the cursor never hides.
    void ITreeNodeOwner.EntryExpandedChanged(TreeNode node)
    {
        if (!node.IsExpanded && Selection.CursorNode is { } cursor && !ReferenceEquals(cursor, node) && cursor.IsOrIsUnder(node))
            Selection.CursorNode = TreeWalk.ParentsOf(cursor).LastOrDefault(parent => !parent.IsExpanded) ?? node;
    }
}
