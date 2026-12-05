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
    // A hover opens it after PopupSubmenu.OpenDelay. A press, Enter and Right open it at once. One card is open at a time.
    internal sealed class ListGroupedSearchCard
    {
        private sealed record CardEntry(PickerItem Item, ContentControl Visual);

        private readonly ListGroupedSearch list;
        private readonly StackPanel panel = new();
        private readonly List<CardEntry> entries = new();
        private readonly DispatcherTimer timer = new() { Interval = PopupSubmenu.OpenDelay };
        private Action? due;
        private int highlighted = -1;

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

        public void Close()
        {
            CancelPending();
            if (Popup.IsOpen)
                Popup.IsOpen = false;
            else
                Clear();
        }

        public void HighlightFirst() => Highlight(UsableAfter(-1, 1));

        // Up and Down stop at the first and the last usable entry.
        public void MoveHighlight(int direction) => Highlight(UsableAfter(highlighted, direction));

        public void PickHighlighted()
        {
            if (highlighted >= 0 && highlighted < entries.Count)
                Pick(entries[highlighted]);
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
                Add(new CardEntry(item, build.CardEntry(item)));
        }

        private void Add(CardEntry entry)
        {
            entries.Add(entry);
            panel.Children.Add(entry.Visual);
            entry.Visual.PointerEntered += (_, _) =>
            {
                if (entry.Item.IsEnabled)
                    Highlight(entries.IndexOf(entry));
            };
            entry.Visual.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton != MouseButton.Left)
                    return;

                Pick(entry);
                e.Handled = true;
            };
            entry.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) =>
            {
                Pick(entry);
                e.Handled = true;
            });
        }

        private void Pick(CardEntry entry)
        {
            if (!entry.Item.IsEnabled || Group is not { } group)
                return;

            Close();
            list.Pick(group, entry.Item);
        }

        private int UsableAfter(int start, int direction)
        {
            for (var index = start + direction; index >= 0 && index < entries.Count; index += direction)
            {
                if (entries[index].Item.IsEnabled)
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
            Clear();
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
