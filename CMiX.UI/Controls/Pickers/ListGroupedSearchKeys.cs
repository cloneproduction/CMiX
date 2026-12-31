// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Controls.Pickers;

// The keys of a ListGroupedSearch. Left and Escape with no text leave the list.
// With no text, Right opens the group of the highlighted entry. Left, Escape and Backspace close the open group.
// A held Enter picks one time only. PickerKeys holds Down, Up, Home, End, Enter and Escape in a search.
internal sealed class ListGroupedSearchKeys
{
    private readonly ListGroupedSearch list;
    private readonly PickerKeys keys;

    public ListGroupedSearchKeys(ListGroupedSearch list, PickerKeys keys)
    {
        this.list = list;
        this.keys = keys;
    }

    // With no search field, the list has the focus and gets the keys of the entries.
    internal void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (!list.ShowsSearch)
            OnEntryKeyDown(sender, e);
    }

    // Before the text box of the search, which takes Left, Right and Backspace.
    internal void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (list.Searching)
            return;

        if (e.Key is Key.Left or Key.Escape or Key.Back)
            e.Handled = list.TryCloseGroup();
        else if (e.Key == Key.Right)
            e.Handled = list.TryOpenGroup();
    }

    internal void OnEntryKeyDown(object? sender, KeyEventArgs e)
    {
        // Left with no text leaves the list as Escape does: the panel is a leaf of a tree, and Left goes back to the entry.
        if (e.Key is Key.Left or Key.Escape && !list.Searching)
        {
            list.RaiseCancelled();
            e.Handled = true;
            return;
        }

        // Before the pick, because a pick can take the list out of its window.
        if (e.Key == Key.Enter)
            PopupHeldEnter.IgnoreUntilUp(list);

        keys.OnKeyDown(sender, e);
    }
}
