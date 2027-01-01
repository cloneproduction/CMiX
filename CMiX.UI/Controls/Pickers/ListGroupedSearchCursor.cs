// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers;

// The highlight over the entries that show in a ListGroupedSearch. PickerKeys moves it.
internal sealed class ListGroupedSearchCursor : IPickerEntries
{
    private readonly ListGroupedSearch list;
    private readonly ListGroupedSearchFilter filter;

    public ListGroupedSearchCursor(ListGroupedSearch list, ListGroupedSearchFilter filter)
    {
        this.list = list;
        this.filter = filter;
    }

    // The index of the highlighted entry in the entries that show, or -1.
    public int Highlighted { get; private set; } = -1;

    // The highlighted entry, or null.
    public PickerEntry? Entry => filter.Shown.ElementAtOrDefault(Highlighted);

    public int Count => filter.Shown.Count;

    public bool Searching => list.Searching;

    public bool IsUsable(int index) => filter.Shown.ElementAtOrDefault(index) is { IsUsable: true };

    public void Clear()
    {
        Entry?.Visual.Classes.Set("highlighted", false);
        Highlighted = -1;
    }

    // The entry of the keys: the list scrolls to it.
    public void Highlight(int index)
    {
        HighlightInPlace(index);
        Entry?.Visual.BringIntoView();
    }

    // The entry under the pointer: the list does not scroll.
    public void HighlightInPlace(int index)
    {
        Clear();
        Highlighted = index;
        Entry?.Visual.Classes.Set("highlighted", true);
        list.RaiseHighlightChanged();
    }

    // The entry with the selected value when it can be picked. Else the first entry that can be picked, else the first header.
    public int FirstStart(object? selectedValue)
    {
        var entries = filter.Shown.ToList();
        var selected = entries.FindIndex(entry => entry.HasValue(selectedValue));
        if (IsUsable(selected))
            return selected;

        var usable = entries.FindIndex(entry => entry.IsUsable);
        if (usable < 0 && entries.Count > 0)
            return 0;

        return usable;
    }

    public void ClearSearch() => list.SearchText = string.Empty;

    // Enter is used even on an entry that does nothing.
    public bool TryActivate(int index, KeyModifiers keyModifiers)
    {
        if (filter.Shown.ElementAtOrDefault(index) is { } entry)
            list.Activate(entry, keyModifiers);
        return true;
    }

    // A click and the release of a press and drag run an entry that is usable and that shows.
    public bool TryActivate(PickerEntry entry, KeyModifiers keyModifiers) =>
        IsUsable(filter.IndexOf(entry)) && TryActivate(filter.IndexOf(entry), keyModifiers);

    public void HighlightUnderPointer(PickerEntry entry)
    {
        var index = filter.IndexOf(entry);
        if (IsUsable(index))
            HighlightInPlace(index);
    }
}
