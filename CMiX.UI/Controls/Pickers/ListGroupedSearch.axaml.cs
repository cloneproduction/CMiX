// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Scroll;
using CMiX.UI.Search;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers
{
    // A list of groups, with a search field above it when ShowsSearch is true. A header shows its entry count. A group over CollapseFrom entries starts closed.
    // ListGroupedSearchKeys holds the keys and ListGroupedSearchEntries builds the entries. ListGroupedSearchCard shows a group beside its entry.
    // An item with a Group is a row that opens its group beside it, at any depth. The list holds the leaves of every level for the search.
    public partial class ListGroupedSearch : UserControl, IPickerEntries
    {
        // Group is the group of the list that holds the entry. A header entry has the Chevron of its group, when the list is collapsible.
        // Opens is the group that the entry opens beside it, or null. InCard is true for an item that shows in a card: the list shows it only as a match of a search.
        private sealed record EntryRef(PickerGroup Group, PickerItem? Item, ContentControl Visual, Chevron? Chevron, PickerGroup? Opens, bool InCard);

        // Every entry of the groups, built once per Groups or Collapsible. A search or a toggle only shows or hides them.
        private readonly List<EntryRef> allEntries = new();

        // The visible entries, in order. The keys and the highlight use their index.
        private readonly List<EntryRef> entries = new();
        private readonly HashSet<PickerGroup> flipped = new();
        private readonly PickerKeys keys;
        private readonly ListGroupedSearchKeys groupKeys;
        private readonly ListGroupedSearchCard card;
        private int highlighted = -1;

        static ListGroupedSearch()
        {
            GroupsProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RebuildIfAttached());
            SearchTextProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RefilterIfAttached());
            CollapseFromProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RefilterIfAttached());
            CollapsibleProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RebuildIfAttached());
            GroupsOpenBesideProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RebuildIfAttached());
            ShowsSearchProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.Focusable = !list.ShowsSearch);
            SelectedValueProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.MarkSelected());
        }

        public ListGroupedSearch()
        {
            keys = new PickerKeys(this);
            groupKeys = new ListGroupedSearchKeys(this, keys);
            card = new ListGroupedSearchCard(this);
            InitializeComponent();
            AddCard(card);
            PART_Search.KeyDown += groupKeys.OnEntryKeyDown;
            KeyDown += groupKeys.OnListKeyDown;
        }

        // The card after an open card. The card asks for it when a row of it opens a group.
        internal ListGroupedSearchCard NewCard()
        {
            var card = new ListGroupedSearchCard(this);
            AddCard(card);
            return card;
        }

        // The popup of a card is a logical child only: the styles of the list reach its entries, and its input does not route
        // through the list to a toggle that holds the list.
        private void AddCard(ListGroupedSearchCard card)
        {
            LogicalChildren.Add(card.Popup);
            card.Closed += (_, _) => FocusKeys();
        }

        public static readonly StyledProperty<IEnumerable<PickerGroup>?> GroupsProperty =
            AvaloniaProperty.Register<ListGroupedSearch, IEnumerable<PickerGroup>?>(nameof(Groups));

        public IEnumerable<PickerGroup>? Groups
        {
            get => GetValue(GroupsProperty);
            set => SetValue(GroupsProperty, value);
        }

        public static readonly StyledProperty<string> SearchTextProperty =
            AvaloniaProperty.Register<ListGroupedSearch, string>(nameof(SearchText), string.Empty);

        public string SearchText
        {
            get => GetValue(SearchTextProperty);
            set => SetValue(SearchTextProperty, value);
        }

        // A group with more entries than this starts closed.
        public static readonly StyledProperty<int> CollapseFromProperty =
            AvaloniaProperty.Register<ListGroupedSearch, int>(nameof(CollapseFrom), 8);

        public int CollapseFrom
        {
            get => GetValue(CollapseFromProperty);
            set => SetValue(CollapseFromProperty, value);
        }

        // True when a click on a header opens and closes its group. Otherwise a header only names its category.
        public static readonly StyledProperty<bool> CollapsibleProperty =
            AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(Collapsible), true);

        public bool Collapsible
        {
            get => GetValue(CollapsibleProperty);
            set => SetValue(CollapsibleProperty, value);
        }

        // False hides the search field. Then the list takes the focus and the keys of the entries, and a typed letter does nothing.
        public static readonly StyledProperty<bool> ShowsSearchProperty =
            AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(ShowsSearch), true);

        public bool ShowsSearch
        {
            get => GetValue(ShowsSearchProperty);
            set => SetValue(ShowsSearchProperty, value);
        }

        // True when a group with a header is one entry, and its items open in a card beside the entry, as a submenu.
        // A search shows the matching items of every group in one level.
        public static readonly StyledProperty<bool> GroupsOpenBesideProperty =
            AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(GroupsOpenBeside));

        public bool GroupsOpenBeside
        {
            get => GetValue(GroupsOpenBesideProperty);
            set => SetValue(GroupsOpenBesideProperty, value);
        }

        // The number of entries that show before the list scrolls. A header counts as an entry.
        public static readonly StyledProperty<int> VisibleEntriesProperty =
            AvaloniaProperty.Register<ListGroupedSearch, int>(nameof(VisibleEntries), 10);

        public int VisibleEntries
        {
            get => GetValue(VisibleEntriesProperty);
            set => SetValue(VisibleEntriesProperty, value);
        }

        // The entry whose item has this Value has the class selected, and the list opens with the highlight on it. Null selects nothing.
        public static readonly StyledProperty<object?> SelectedValueProperty =
            AvaloniaProperty.Register<ListGroupedSearch, object?>(nameof(SelectedValue));

        public object? SelectedValue
        {
            get => GetValue(SelectedValueProperty);
            set => SetValue(SelectedValueProperty, value);
        }

        // The key of the category icon of a header, from the Kind of the group. A header shows no icon when it gives null.
        public Func<object?, string?>? KindIconKey { get; set; }

        private Func<PickerItem, Control?>? trailingContent;

        // Gives the control at the end of each entry, one per item, or null for no control. It shows while the pointer is over the entry.
        public Func<PickerItem, Control?>? TrailingContent
        {
            get => trailingContent;
            set
            {
                trailingContent = value;
                RebuildIfAttached();
            }
        }

        public event EventHandler<PickerPickedEventArgs>? Picked;

        // The user asked to leave the list: Escape or Left with an empty field.
        public event EventHandler? Cancelled;

        // The text of the visible entries, in order: a header gives its text, and an entry gives its text. A test reads them.
        public IReadOnlyList<string> VisibleTexts => entries.Select(entry => entry.Item?.Text ?? entry.Group.Header).ToList();

        // The index of the highlighted entry in the visible entries, or -1.
        public int HighlightedIndex => highlighted;

        public IReadOnlyList<ContentControl> EntryVisuals => entries.Select(entry => entry.Visual).ToList();

        // The list keeps the search field while it builds its entries again, so a mark on it holds.
        public Control SearchField => PART_Search;

        // The first card, the one that opens beside an entry of the list. A test reads it.
        internal ListGroupedSearchCard Card => card;

        // The entry of an item, or null when the list has not shown it. The list builds its entries again each time it shows.
        public Control? EntryOf(PickerItem item) => allEntries.FirstOrDefault(entry => ReferenceEquals(entry.Item, item))?.Visual;

        // The header of a group or the entry that opens it beside, or null when the group has no header.
        public Control? EntryOf(PickerGroup group) => allEntries.FirstOrDefault(entry => entry.Item is null && ReferenceEquals(entry.Group, group))?.Visual;

        // The state of a group: open or closed, as the user sees it.
        public bool IsOpen(PickerGroup group) => !Collapsible || !group.HasHeader || Searching || StartsOpen(group) != flipped.Contains(group);

        // A group starts open when it is small and has an entry that can be picked.
        private bool StartsOpen(PickerGroup group) => group.Items.Count <= CollapseFrom && group.HasEnabledItems;

        internal bool Searching => !string.IsNullOrEmpty(SearchText);

        // The group of the highlighted entry when it is a header, else null.
        internal PickerGroup? HighlightedHeader
        {
            get
            {
                if (highlighted >= 0 && highlighted < entries.Count && entries[highlighted].Item is null)
                    return entries[highlighted].Group;

                return null;
            }
        }

        // A header entry opens a card beside it, and the search shows no header.
        internal bool OpensBeside(PickerGroup group) => GroupsOpenBeside && group.HasHeader;

        // True when the highlighted entry opens a group beside it.
        internal bool HighlightedOpensBeside => highlighted >= 0 && highlighted < entries.Count && entries[highlighted].Opens is not null;

        internal void RaiseCancelled() => Cancelled?.Invoke(this, EventArgs.Empty);

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // Each time the list appears it starts without a filter and with the first state of its groups.
            SearchText = string.Empty;
            flipped.Clear();
            Rebuild();
            if (ShowsSearch)
                PART_Search.FocusWhenShown();
            else
                Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Input);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            card.Close();
            base.OnDetachedFromVisualTree(e);
        }

        // The keys go to the search field, or to the list when it has no search field.
        private void FocusKeys()
        {
            if (!this.IsAttachedToVisualTree())
                return;

            if (ShowsSearch)
                PART_Search.FocusInput();
            else
                Focus();
        }

        private void RebuildIfAttached()
        {
            if (this.IsAttachedToVisualTree())
                Rebuild();
        }

        private void RefilterIfAttached()
        {
            if (this.IsAttachedToVisualTree())
                Refilter();
        }

        private void Rebuild()
        {
            BuildEntries();
            Refilter();
        }

        private void Refilter()
        {
            card.Close();
            ShowEntries();
            keys.Reset(FirstStart());
        }

        private void RefilterKeepingHeader(PickerGroup group)
        {
            ShowEntries();
            var start = entries.FindIndex(entry => entry.Item is null && entry.Group == group);
            keys.Reset(start < 0 ? FirstStart() : start);
        }

        private void BuildEntries()
        {
            PART_Entries.Children.Clear();
            allEntries.Clear();

            var build = ListGroupedSearchEntries.For(this);
            foreach (var group in Groups ?? Array.Empty<PickerGroup>())
            {
                if (OpensBeside(group))
                {
                    Add(new EntryRef(group, null, build.GroupEntryOpensBeside(group), null, group, InCard: false));
                    AddLeaves(build, group, group);
                    continue;
                }

                if (group.HasHeader)
                {
                    var chevron = build.ChevronOf(group);
                    Add(new EntryRef(group, null, build.HeaderEntry(group, chevron), chevron, null, InCard: false));
                }

                foreach (var item in group.Items)
                {
                    if (item.OpensGroup)
                    {
                        Add(new EntryRef(group, item, build.ItemEntryOpensBeside(item), null, item.Group, InCard: false));
                        AddLeaves(build, group, item.Group!);
                    }
                    else
                    {
                        Add(new EntryRef(group, item, build.EntryOfItem(item), null, null, InCard: false));
                    }
                }
            }

            MarkSelected();
        }

        // The leaves of a group that shows in a card, at every depth. They show in the list only as the matches of a search.
        private void AddLeaves(ListGroupedSearchEntries build, PickerGroup group, PickerGroup inCard)
        {
            foreach (var item in inCard.Leaves)
                Add(new EntryRef(group, item, build.EntryOfItem(item), null, null, InCard: true));
        }

        private bool IsSelected(EntryRef entry) => entry.Item is not null && SelectedValue is not null && Equals(entry.Item.Value, SelectedValue);

        private void MarkSelected()
        {
            foreach (var entry in allEntries)
                entry.Visual.Classes.Set("selected", IsSelected(entry));
        }

        // A header shows when its group has a match. An item shows when it matches and its group is open.
        // A group that opens beside its entry shows its entry, or only its matching items while the list searches.
        // An item that opens a group shows while the list does not search. An item of a card shows only as a match of a search.
        private void ShowEntries()
        {
            ClearHighlight();
            entries.Clear();

            var shown = 0;
            foreach (var groupEntries in allEntries.GroupBy(entry => entry.Group))
            {
                var beside = OpensBeside(groupEntries.Key);
                var headerShows = !Searching || groupEntries.Any(entry => entry.Item is { OpensGroup: false } item && Matches(item));
                var isOpen = IsOpen(groupEntries.Key);
                if (headerShows)
                    shown++;

                foreach (var entry in groupEntries)
                {
                    bool isVisible;
                    if (entry.InCard)
                        isVisible = Searching && Matches(entry.Item!);
                    else if (entry.Item is null && beside)
                        isVisible = !Searching;
                    else if (entry.Item is null)
                        isVisible = headerShows;
                    else if (entry.Item.OpensGroup)
                        isVisible = !Searching && isOpen;
                    else
                        isVisible = headerShows && isOpen && Matches(entry.Item);

                    entry.Visual.IsVisible = isVisible;
                    if (entry.Chevron is not null)
                        entry.Chevron.IsOpen = isOpen;
                    if (isVisible)
                        entries.Add(entry);
                }
            }

            PART_NoMatch.IsVisible = Searching && shown == 0;
        }

        private bool Matches(PickerItem item) => !Searching || SearchRules.Matches(SearchText, item.Text);

        private void ClearHighlight()
        {
            if (highlighted >= 0 && highlighted < entries.Count)
                entries[highlighted].Visual.Classes.Set("highlighted", false);

            highlighted = -1;
        }

        // The selected entry when it shows and can be picked.
        // Else the first entry that can be picked or that opens a group with an entry that can be picked, else the first header.
        private int FirstStart()
        {
            var selected = entries.FindIndex(IsSelected);
            if (IsUsable(selected))
                return selected;

            var start = entries.FindIndex(CanStart);
            return start < 0 && entries.Count > 0 ? 0 : start;
        }

        private static bool CanStart(EntryRef entry)
        {
            if (entry.Opens is not null)
                return entry.Opens.HasEnabledItems;

            return entry.Item is { IsEnabled: true };
        }

        // The handlers find the index of the entry in the visible entries at the time of the event.
        private void Add(EntryRef entry)
        {
            allEntries.Add(entry);
            PART_Entries.Children.Add(entry.Visual);
            entry.Visual.PointerEntered += (_, _) =>
            {
                var index = entries.IndexOf(entry);
                if (IsUsable(index))
                    Highlight(index);

                ScheduleCard(entry);
            };
            entry.Visual.PointerExited += (_, _) => card.CancelPending();

            // A press opens the card at once, so a drag to an entry of the card and the release pick it (see PopupPressDrag).
            entry.Visual.PointerPressed += (_, e) =>
            {
                if (entry.Opens is not null && e.GetCurrentPoint(entry.Visual).Properties.IsLeftButtonPressed)
                    OpenCard(entry);
            };
            entry.Visual.PointerReleased += (_, e) =>
            {
                if (e.Source is Visual source && PopupPressDrag.IsInTrailing(source, entry.Visual))
                    return;

                if (e.InitialPressMouseButton == MouseButton.Left && TryActivateEntry(entry))
                    e.Handled = true;
            };
            entry.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) =>
            {
                if (TryActivateEntry(entry))
                    e.Handled = true;
            });
        }

        // A click and the release of a press and drag run an entry that is usable.
        private bool TryActivateEntry(EntryRef entry)
        {
            var index = entries.IndexOf(entry);
            if (!IsUsable(index))
                return false;

            Activate(index);
            return true;
        }

        // A hover on an entry that opens a group opens its card after the delay. A hover on another entry closes the open card after the delay.
        private void ScheduleCard(EntryRef entry)
        {
            if (entry.Opens is not null)
                card.ScheduleOpen(entry.Opens, entry.Visual);
            else
                card.ScheduleClose();
        }

        private void OpenCard(EntryRef entry)
        {
            var index = entries.IndexOf(entry);
            if (index < 0 || entry.Opens is null)
                return;

            Highlight(index);
            card.Open(entry.Opens, entry.Visual);
        }

        // Opens the card of the highlighted entry that opens a group and highlights its first entry. Enter and Right use it.
        internal void OpenCardFromKeys()
        {
            if (!HighlightedOpensBeside)
                return;

            OpenCard(entries[highlighted]);
            card.HighlightFirst();
        }

        // A pick in the list or in its card. The popup chain sees the pick first, because a handler of Picked can close the popup that holds the list.
        internal void Pick(PickerGroup group, PickerItem item)
        {
            PopupClose.RaisePicked(this);
            Picked?.Invoke(this, new PickerPickedEventArgs(group, item));
        }

        // A header and an entry that is enabled can be highlighted, clicked and picked. An entry that is not enabled cannot.
        // An entry that opens a group beside can always be highlighted.
        private bool IsUsable(int index)
        {
            if (index < 0 || index >= entries.Count)
                return false;

            var entry = entries[index];
            if (entry.Opens is not null)
                return true;

            if (entry.Item is not null)
                return entry.Item.IsEnabled;

            return Collapsible;
        }

        private void ScrollToHighlight()
        {
            if (highlighted >= 0)
                entries[highlighted].Visual.BringIntoView();
        }

        private void Highlight(int index)
        {
            if (highlighted >= 0 && highlighted < entries.Count)
                entries[highlighted].Visual.Classes.Set("highlighted", false);

            highlighted = index;
            if (highlighted < 0)
                return;

            entries[highlighted].Visual.Classes.Set("highlighted", true);
        }

        // A header opens or closes its group. An entry that opens a group opens its card. An entry is picked.
        private void Activate(int index)
        {
            if (index < 0 || index >= entries.Count)
                return;

            var entry = entries[index];
            if (entry.Opens is not null)
            {
                OpenCard(entry);
                return;
            }

            if (entry.Item is { IsEnabled: false })
                return;

            if (entry.Item is null)
            {
                Toggle(entry.Group);
                return;
            }

            Pick(entry.Group, entry.Item);
        }

        int IPickerEntries.Count => entries.Count;

        int IPickerEntries.Highlighted => highlighted;

        bool IPickerEntries.Searching => Searching;

        bool IPickerEntries.IsUsable(int index) => IsUsable(index);

        void IPickerEntries.Highlight(int index)
        {
            Highlight(index);
            ScrollToHighlight();
        }

        void IPickerEntries.ClearSearch() => SearchText = string.Empty;

        // Enter is used even on an entry that does nothing. Enter on a group entry opens its card with its first entry highlighted.
        bool IPickerEntries.TryActivate(int index)
        {
            Activate(index);
            if (card.IsOpen)
                card.HighlightFirst();
            return true;
        }

        private void Toggle(PickerGroup group)
        {
            // While the list searches, every group is open and a click changes nothing.
            if (Searching)
                return;

            if (!flipped.Remove(group))
                flipped.Add(group);

            RefilterKeepingHeader(group);
        }

        internal void Open(PickerGroup group)
        {
            if (!Searching && !IsOpen(group))
                Toggle(group);
        }

        internal void Close(PickerGroup group)
        {
            if (!Searching && IsOpen(group))
                Toggle(group);
        }
    }
}
