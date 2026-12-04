// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers
{
    // The keys of a ListGroupedSearch. Right and Left open and close a header, Left with no text and Escape leave the list.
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

        // With no search field, the list has the focus and gets the keys of the rows.
        internal void OnListKeyDown(object? sender, KeyEventArgs e)
        {
            if (!list.ShowsSearch)
                OnRowKeyDown(sender, e);
        }

        internal void OnRowKeyDown(object? sender, KeyEventArgs e)
        {
            var header = list.HighlightedHeader;
            switch (e.Key)
            {
                case Key.Right when header != null && !list.Searching:
                    list.Open(header);
                    e.Handled = true;
                    break;

                case Key.Left when header != null && !list.Searching:
                    list.Close(header);
                    e.Handled = true;
                    break;

                // Left with no text leaves the list as Escape does: the panel is a leaf of a tree, and Left goes back to the row.
                case Key.Left or Key.Escape when !list.Searching:
                    list.RaiseCancelled();
                    e.Handled = true;
                    break;

                default:
                    keys.OnKeyDown(sender, e);
                    break;
            }
        }
    }
}
