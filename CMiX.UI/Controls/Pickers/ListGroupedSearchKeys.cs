// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers;

// The keys of a ListGroupedSearch. Left and Escape with no text leave the list.
// With no text, Right opens the group of the highlighted entry. Left, Escape and Backspace close the open group.
// A held Enter picks one time only. PickerKeys holds Down, Up, Home, End, Enter and Escape in a search.
internal sealed class ListGroupedSearchKeys
{
    private readonly ListGroupedSearch list;
    private readonly PickerKeys keys;

    // True from the first key down of Enter to its key up. A key down while it is true is a repeat of the held key.
    private bool isEnterDown;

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
        if (e.Key == Key.Enter)
        {
            e.Handled = isEnterDown;
            isEnterDown = true;
            return;
        }

        if (list.Searching)
            return;

        if (e.Key is Key.Left or Key.Escape or Key.Back)
            e.Handled = list.TryCloseGroup();
        else if (e.Key == Key.Right)
            e.Handled = list.TryOpenGroup();
    }

    internal void OnPreviewKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            ForgetEnter();
    }

    // A list that closed got no key up.
    internal void ForgetEnter() => isEnterDown = false;

    internal void OnEntryKeyDown(object? sender, KeyEventArgs e)
    {
        // Left with no text leaves the list as Escape does: the panel is a leaf of a tree, and Left goes back to the entry.
        if (e.Key is Key.Left or Key.Escape && !list.Searching)
        {
            list.RaiseCancelled();
            e.Handled = true;
            return;
        }

        keys.OnKeyDown(sender, e);
    }
}
