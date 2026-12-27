// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers;

// The keys of a ListGroupedSearch. Left and Escape with no text leave the list.
// PickerKeys holds Down, Up, Home, End, Enter and Escape in a search.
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
