// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers
{
    // The keys of a ListGroupedSearch. Right and Left open and close a header, Left with no text and Escape leave the list.
    // Right opens the card of a group entry that opens beside. While the card is open, Up, Down, Enter, Left and Escape act on the card.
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
            if (list.Card.IsOpen)
            {
                OnCardKeyDown(e);
                if (e.Handled)
                    return;
            }

            var header = list.HighlightedHeader;
            switch (e.Key)
            {
                case Key.Right when header != null && list.OpensBeside(header) && !list.Searching:
                    list.OpenCardFromKeys();
                    e.Handled = true;
                    break;

                case Key.Right when header != null && !list.Searching:
                    list.Open(header);
                    e.Handled = true;
                    break;

                case Key.Left when header != null && !list.OpensBeside(header) && !list.Searching:
                    list.Close(header);
                    e.Handled = true;
                    break;

                // Left with no text leaves the list as Escape does: the panel is a leaf of a tree, and Left goes back to the entry.
                case Key.Left or Key.Escape when !list.Searching:
                    list.RaiseCancelled();
                    e.Handled = true;
                    break;

                default:
                    keys.OnKeyDown(sender, e);
                    break;
            }
        }

        // Up and Down move in the open card, Enter picks its entry, Left and Escape close it. The other keys go to the list.
        private void OnCardKeyDown(KeyEventArgs e)
        {
            var card = list.Card;
            switch (e.Key)
            {
                case Key.Down:
                    card.MoveHighlight(1);
                    e.Handled = true;
                    break;

                case Key.Up:
                    card.MoveHighlight(-1);
                    e.Handled = true;
                    break;

                case Key.Enter:
                    card.PickHighlighted();
                    e.Handled = true;
                    break;

                case Key.Left or Key.Escape:
                    card.Close();
                    e.Handled = true;
                    break;
            }
        }
    }
}
