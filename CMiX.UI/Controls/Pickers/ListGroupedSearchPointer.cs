// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Controls.Pickers;

// The pointer over a ListGroupedSearch: it highlights an entry, and a click or the release of a press and drag runs the entry.
internal sealed class ListGroupedSearchPointer
{
    private readonly ListGroupedSearch list;
    private readonly ListGroupedSearchCursor cursor;

    // The place of the pointer at its last move over the list, or null.
    private Point? pointerAt;

    public ListGroupedSearchPointer(ListGroupedSearch list, ListGroupedSearchCursor cursor)
    {
        this.list = list;
        this.cursor = cursor;
        list.AddHandler(InputElement.PointerMovedEvent, List_PointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    // An entry lives as long as its visual, so the handlers stay on it.
    public void Watch(PickerEntry entry)
    {
        entry.Visual.PointerEntered += (_, e) => OnEntered(entry, e);
        entry.Visual.PointerReleased += (_, e) => OnReleased(entry, e);
        entry.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) => OnPick(entry, e));
    }

    private void List_PointerMoved(object? sender, PointerEventArgs e) => pointerAt = e.GetPosition(list);

    // An entry that moves under a still pointer gets no highlight.
    private void OnEntered(PickerEntry entry, PointerEventArgs e)
    {
        if (e.GetPosition(list) != pointerAt)
            cursor.HighlightUnderPointer(entry);
    }

    private void OnReleased(PickerEntry entry, PointerReleasedEventArgs e)
    {
        if (e.Source is Visual source && PopupPressDrag.IsInTrailing(source, entry.Visual))
            return;

        if (e.InitialPressMouseButton == MouseButton.Left && cursor.TryActivate(entry, e.KeyModifiers))
            e.Handled = true;
    }

    private void OnPick(PickerEntry entry, RoutedEventArgs e)
    {
        if (cursor.TryActivate(entry, KeyModifiers.None))
            e.Handled = true;
    }
}
