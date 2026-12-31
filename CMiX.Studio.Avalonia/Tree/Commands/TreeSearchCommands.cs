// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Tree.Drag;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The commands of the search of the tree. It lives as long as the search and the drag, so its subscriptions need no end.
public sealed partial class TreeSearchCommands
{
    private readonly TreeSearch search;
    private readonly TreeSearchCursor searchCursor;
    private readonly TreeDragState drag;
    private readonly TreeViewSet views;
    private readonly TreeKeyRules keyRules;

    public TreeSearchCommands(TreeSearch search, TreeSearchCursor searchCursor, TreeDragState drag, TreeViewSet views, TreeKeyRules keyRules)
    {
        this.search = search;
        this.searchCursor = searchCursor;
        this.drag = drag;
        this.views = views;
        this.keyRules = keyRules;
        search.ActiveChanged += OnSearchActiveChanged;
        drag.DraggingChanged += OnDraggingChanged;
    }

    public event EventHandler? SearchFocusRequested;

    [RelayCommand(CanExecute = nameof(CanRunTreeKey))]
    public void FocusSearch()
    {
        if (!drag.IsDragging)
            SearchFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanRunTreeKey() => keyRules.CanRunTreeKey();

    [RelayCommand]
    public void LeaveSearch()
    {
        if (drag.IsDragging)
            views.CancelDrag();
        else if (search.SearchText.Length > 0)
            search.SearchText = string.Empty;
        else
            FocusTree();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToNextMatch()
    {
        if (!drag.IsDragging)
            searchCursor.MoveCursorToNextMatch();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void MoveCursorToPreviousMatch()
    {
        if (!drag.IsDragging)
            searchCursor.MoveCursorToPreviousMatch();
    }

    [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
    public void FocusTree() => views.ActiveView()?.FocusTree();

    private bool CanRunSearchKey() => !drag.IsDragging;

    [RelayCommand(CanExecute = nameof(CanClearSearch))]
    private void ClearSearch()
    {
        search.ClearSearchText();
        FocusTree();
    }

    private bool CanClearSearch() => search.IsSearchActive && !drag.IsDragging;

    private void OnSearchActiveChanged() => ClearSearchCommand.NotifyCanExecuteChanged();

    private void OnDraggingChanged()
    {
        FocusSearchCommand.NotifyCanExecuteChanged();
        ClearSearchCommand.NotifyCanExecuteChanged();
    }
}
