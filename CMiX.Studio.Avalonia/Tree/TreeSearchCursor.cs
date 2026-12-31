// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

// Moves the cursor through the matches of the search, and keeps it on a row that the tree shows.
public sealed class TreeSearchCursor
{
    private readonly TreeSelection selection;
    private readonly TreeSearch search;
    private readonly TreeOpenState openState;
    private readonly TreeViewSet views;

    public TreeSearchCursor(TreeSelection selection, TreeSearch search, TreeOpenState openState, TreeViewSet views)
    {
        this.selection = selection;
        this.search = search;
        this.openState = openState;
        this.views = views;
        search.MatchesOfTextChanged += OnMatchesOfTextChanged;
        search.SearchEnded += OnSearchEnded;
    }

    public void MoveCursorToNextMatch() => MoveCursorTo(search.MoveToMatch(selection.CursorNode, 1));

    public void MoveCursorToPreviousMatch() => MoveCursorTo(search.MoveToMatch(selection.CursorNode, -1));

    // In a search, the cursor stays on an entry that the search shows. Else it goes to the nearest match. With no match it stays.
    internal void KeepCursorShown()
    {
        if (!search.IsSearchActive)
            return;

        if (selection.CursorNode is null)
            MoveCursorTo(search.SearchMatches.FirstOrDefault());
        else if (!TreeSearchFilter.Matches.Shows(selection.CursorNode))
            MoveCursorTo(TreeSearch.NearestMatch(selection.CursorNode));
    }

    // After a change of the language. The cursor stays on its entry when the entry still matches, and the view reveals it.
    internal void KeepCursorOnMatch()
    {
        if (selection.CursorNode is { Search.IsSearchMatch: true } cursor)
            MoveCursorTo(cursor);
        else
            KeepCursorShown();
    }

    // An entry that closes over the cursor gives the cursor to the highest closed parent, so the cursor never hides.
    internal void LeaveClosed(TreeNode node)
    {
        if (!node.IsExpanded && selection.CursorNode is { } cursor && !ReferenceEquals(cursor, node) && cursor.IsOrIsUnder(node))
            selection.CursorNode = TreeWalk.ParentsOf(cursor).LastOrDefault(parent => !parent.IsExpanded) ?? node;
    }

    // The cursor of a removed row goes to the nearest match, else to the selected row.
    internal void LeaveRemoved(TreeNode removed)
    {
        if (selection.CursorNode is not null && selection.CursorNode.IsOrIsUnder(removed))
            selection.CursorNode = NearestMatchBeside(removed) ?? selection.SelectedRowBeside(removed);
    }

    // Null with no search. The selected row can be in another layer than the removed row.
    private TreeNode? NearestMatchBeside(TreeNode removed) => search.IsSearchActive ? TreeSearch.NearestMatch(removed) : null;

    private void OnMatchesOfTextChanged() => MoveCursorTo(search.SearchMatches.FirstOrDefault());

    private void OnSearchEnded() => KeepTargetsInView();

    private void MoveCursorTo(TreeNode? match)
    {
        if (match is null)
            return;

        selection.CursorNode = match;
        views.ActiveView()?.RevealEntry(match);
    }

    // The own open state shows again: the parents of the selected entry and of the cursor entry open, and the view shows the cursor entry.
    private void KeepTargetsInView()
    {
        if (selection.SelectedNode is not null)
            openState.OpenParents(selection.SelectedNode);
        if (selection.CursorNode is not { } cursor)
            return;

        openState.OpenParents(cursor);
        views.ActiveView()?.RevealEntry(cursor);
    }
}
