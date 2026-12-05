// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers
{
    // The cursor over the entries of a search list and the keys of its search field. The list keeps the highlighted entry.
    internal sealed class PickerKeys
    {
        private readonly IPickerEntries entries;

        public PickerKeys(IPickerEntries entries)
        {
            this.entries = entries;
        }

        // Highlights the entry at the index, kept inside the entries, or no entry when there are none.
        public void Reset(int index) => entries.Highlight(entries.Count == 0 ? -1 : Math.Clamp(index, 0, entries.Count - 1));

        public void Next() => Reset(UsableAfter(entries.Highlighted, 1));

        public void Previous() => Reset(UsableAfter(entries.Highlighted, -1));

        public void First() => Reset(UsableAfter(-1, 1));

        public void Last() => Reset(UsableAfter(entries.Count, -1));

        // Home and End from a text box move its caret, so they reach the entries only from another control.
        public void OnKeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Down:
                    Next();
                    e.Handled = true;
                    break;

                case Key.Up:
                    Previous();
                    e.Handled = true;
                    break;

                case Key.Enter:
                    e.Handled = entries.TryActivate(entries.Highlighted);
                    break;

                case Key.Home when e.Source is not TextBox:
                    First();
                    e.Handled = true;
                    break;

                case Key.End when e.Source is not TextBox:
                    Last();
                    e.Handled = true;
                    break;

                case Key.Escape when entries.Searching:
                    entries.ClearSearch();
                    e.Handled = true;
                    break;
            }
        }

        // The first usable entry after the start in the direction, or the highlighted entry when there is none.
        private int UsableAfter(int start, int direction)
        {
            for (var index = start + direction; index >= 0 && index < entries.Count; index += direction)
            {
                if (entries.IsUsable(index))
                    return index;
            }

            return entries.Highlighted;
        }
    }
}
