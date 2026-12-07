// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Popups.Input;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers
{
    // The card of a ListGroupedSearch that shows the items of one group beside the entry of the group, as a submenu.
    // A hover opens it after PopupSubmenu.OpenDelay. A press, Enter and Right open it at once.
    // An item with a Group is a row of the card that opens one more card beside it, Next. The cards along one path are open at once.
    internal sealed class ListGroupedSearchCard
    {
        private sealed record CardEntry(PickerItem Item, ContentControl Visual);

        private readonly ListGroupedSearch list;
        private readonly StackPanel panel = new();
        private readonly List<CardEntry> entries = new();
        private readonly DispatcherTimer timer = new() { Interval = PopupSubmenu.OpenDelay };
        private Action? due;
        private int highlighted = -1;
        private ListGroupedSearchCard? next;

        public ListGroupedSearchCard(ListGroupedSearch list)
        {
            this.list = list;
            Popup = PopupSubmenu.Of(panel);
            Popup.Closed += OnClosed;
            timer.Tick += OnTick;
        }

        public Popup Popup { get; }

        // The group of the open card, or null.
        public PickerGroup? Group { get; private set; }

        public bool IsOpen => Popup.IsOpen;

        public IReadOnlyList<ContentControl> EntryVisuals => entries.Select(entry => entry.Visual).ToList();

        public int HighlightedIndex => highlighted;

        // The card that a row of this card opens, or null when no row has opened one yet.
        public ListGroupedSearchCard? Next => next;

        // The last open card along the path, this card when its Next is closed. The keys act on it.
        public ListGroupedSearchCard Innermost => next is { IsOpen: true } ? next.Innermost : this;

        public event EventHandler? Closed;

        public void ScheduleOpen(PickerGroup group, Control entry) => Schedule(() => Open(group, entry));

        // The pointer rests on an entry that opens nothing, so the open card closes after the delay.
        public void ScheduleClose()
        {
            if (IsOpen)
                Schedule(Close);
            else
                CancelPending();
        }

        public void CancelPending()
        {
            timer.Stop();
            due = null;
        }

        // A card that is open for the group stays as it is.
        public void Open(PickerGroup group, Control entry)
        {
            CancelPending();
            if (IsOpen && ReferenceEquals(Group, group))
                return;

            Close();
            Group = group;
            Build(group);
            PopupSubmenu.OpenBeside(Popup, entry, list);
        }

        // Closes this card and the cards after it.
        public void Close()
        {
            CancelPending();
            next?.Close();
            if (Popup.IsOpen)
                Popup.IsOpen = false;
            else
                Clear();
        }

        public void HighlightFirst() => Highlight(UsableAfter(-1, 1));

        // Up and Down stop at the first and the last usable entry.
        public void MoveHighlight(int direction) => Highlight(UsableAfter(highlighted, direction));

        // True when the highlighted row opens a group beside it.
        public bool HighlightedOpensGroup => highlighted >= 0 && highlighted < entries.Count && entries[highlighted].Item.OpensGroup;

        // Enter: a row that opens a group opens its card with the first entry highlighted, an entry is picked.
        public void ActivateHighlighted()
        {
            if (highlighted >= 0 && highlighted < entries.Count)
                Activate(entries[highlighted]);
        }

        // Right: opens the card of the highlighted row and highlights its first entry.
        public void OpenHighlighted()
        {
            if (HighlightedOpensGroup)
                OpenNext(entries[highlighted]);
        }

        private void Schedule(Action action)
        {
            due = action;
            timer.Stop();
            timer.Start();
        }

        private void OnTick(object? sender, EventArgs e)
        {
            var action = due;
            CancelPending();
            action?.Invoke();
        }

        private void Build(PickerGroup group)
        {
            panel.Children.Clear();
            entries.Clear();
            highlighted = -1;
            panel.Spacing = ThemeResource.Get(list, "SpacingItem", 2.0);

            var build = ListGroupedSearchEntries.For(list);
            foreach (var item in group.Items)
                Add(new CardEntry(item, EntryOf(build, item)));
        }

        private static ContentControl EntryOf(ListGroupedSearchEntries build, PickerItem item)
        {
            if (item.OpensGroup)
                return build.ItemEntryOpensBeside(item);

            return build.CardEntry(item);
        }

        // A hover on a row that opens a group opens its card after the delay. A hover on another row closes the cards after this one.
        // A press on a row that opens a group opens its card at once. A release and the release of a press and drag run the row.
        private void Add(CardEntry entry)
        {
            entries.Add(entry);
            panel.Children.Add(entry.Visual);
            entry.Visual.PointerEntered += (_, _) =>
            {
                if (IsUsable(entry))
                    Highlight(entries.IndexOf(entry));

                ScheduleNext(entry);
            };
            entry.Visual.PointerExited += (_, _) => next?.CancelPending();
            entry.Visual.PointerPressed += (_, e) =>
            {
                if (entry.Item.OpensGroup && e.GetCurrentPoint(entry.Visual).Properties.IsLeftButtonPressed)
                    OpenNext(entry);
            };
            entry.Visual.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton != MouseButton.Left)
                    return;

                Activate(entry);
                e.Handled = true;
            };
            entry.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) =>
            {
                Activate(entry);
                e.Handled = true;
            });
        }

        private void ScheduleNext(CardEntry entry)
        {
            if (entry.Item.OpensGroup)
                NextCard.ScheduleOpen(entry.Item.Group!, entry.Visual);
            else
                next?.ScheduleClose();
        }

        // The card after this one, made on the first use.
        private ListGroupedSearchCard NextCard => next ??= list.NewCard();

        private void Activate(CardEntry entry)
        {
            if (entry.Item.OpensGroup)
                OpenNext(entry);
            else
                Pick(entry);
        }

        private void OpenNext(CardEntry entry)
        {
            Highlight(entries.IndexOf(entry));
            NextCard.Open(entry.Item.Group!, entry.Visual);
            NextCard.HighlightFirst();
        }

        // A pick closes every card of the list.
        private void Pick(CardEntry entry)
        {
            if (!entry.Item.IsEnabled || Group is not { } group)
                return;

            list.Card.Close();
            list.Pick(group, entry.Item);
        }

        // A row that opens a group can always be highlighted, as a group entry of the list.
        private static bool IsUsable(CardEntry entry) => entry.Item.OpensGroup || entry.Item.IsEnabled;

        private int UsableAfter(int start, int direction)
        {
            for (var index = start + direction; index >= 0 && index < entries.Count; index += direction)
            {
                if (IsUsable(entries[index]))
                    return index;
            }

            return highlighted;
        }

        private void Highlight(int index)
        {
            if (highlighted >= 0 && highlighted < entries.Count)
                entries[highlighted].Visual.Classes.Set("highlighted", false);

            highlighted = index;
            if (highlighted < 0)
                return;

            entries[highlighted].Visual.Classes.Set("highlighted", true);
            entries[highlighted].Visual.BringIntoView();
        }

        private void Clear()
        {
            Group = null;
            highlighted = -1;
            entries.Clear();
            panel.Children.Clear();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            next?.Close();
            Clear();
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
