// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Scroll;
using CMiX.UI.Search;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers
{
    // A list of groups, with a search field above it when ShowsSearch is true. A header shows its row count. A group over CollapseFrom rows starts closed.
    // ListGroupedSearchKeys holds the keys and ListGroupedSearchRows builds the rows. ListGroupedSearchCard shows a group beside its row.
    public partial class ListGroupedSearch : UserControl, IPickerRows
    {
        // A header row has the Chevron of its group, when the list is collapsible.
        private sealed record RowRef(PickerGroup Group, PickerItem? Item, ContentControl Visual, Chevron? Chevron);

        // Every row of the groups, built once per Groups or Collapsible. A search or a toggle only shows or hides them.
        private readonly List<RowRef> allRows = new();

        // The visible rows, in order. The keys and the highlight use their index.
        private readonly List<RowRef> rows = new();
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
        }

        public ListGroupedSearch()
        {
            keys = new PickerKeys(this);
            groupKeys = new ListGroupedSearchKeys(this, keys);
            card = new ListGroupedSearchCard(this);
            InitializeComponent();
            // The popup of the card is a logical child only: the styles of the list reach its rows, and its input does not route
            // through the list to a toggle that holds the list.
            LogicalChildren.Add(card.Popup);
            card.Closed += (_, _) => FocusKeys();
            PART_Search.KeyDown += groupKeys.OnRowKeyDown;
            KeyDown += groupKeys.OnListKeyDown;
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

        // A group with more rows than this starts closed.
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

        // False hides the search field. Then the list takes the focus and the keys of the rows, and a typed letter does nothing.
        public static readonly StyledProperty<bool> ShowsSearchProperty =
            AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(ShowsSearch), true);

        public bool ShowsSearch
        {
            get => GetValue(ShowsSearchProperty);
            set => SetValue(ShowsSearchProperty, value);
        }

        // True when a group with a header is one row, and its items open in a card beside the row, as a submenu.
        // A search shows the matching items of every group in one level.
        public static readonly StyledProperty<bool> GroupsOpenBesideProperty =
            AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(GroupsOpenBeside));

        public bool GroupsOpenBeside
        {
            get => GetValue(GroupsOpenBesideProperty);
            set => SetValue(GroupsOpenBesideProperty, value);
        }

        // The number of rows that show before the list scrolls. A header counts as a row.
        public static readonly StyledProperty<int> VisibleRowsProperty =
            AvaloniaProperty.Register<ListGroupedSearch, int>(nameof(VisibleRows), 10);

        public int VisibleRows
        {
            get => GetValue(VisibleRowsProperty);
            set => SetValue(VisibleRowsProperty, value);
        }

        // The color of the category icon of a header, from the Kind of the group. A header shows no icon when it gives null.
        public Func<object?, IBrush?>? KindBrush { get; set; }

        // The key of the category icon of a header, from the Kind of the group. A header shows no icon when it gives null.
        public Func<object?, string?>? KindIconKey { get; set; }

        public event EventHandler<PickerPickedEventArgs>? Picked;

        // The user asked to leave the list: Escape or Left with an empty field.
        public event EventHandler? Cancelled;

        // The text of the visible rows, in order: a header gives its text, and a row gives its text. A test reads them.
        public IReadOnlyList<string> VisibleTexts => rows.Select(row => row.Item?.Text ?? row.Group.Header).ToList();

        // The index of the highlighted row in the visible rows, or -1.
        public int HighlightedIndex => highlighted;

        public IReadOnlyList<ContentControl> RowVisuals => rows.Select(row => row.Visual).ToList();

        // The card that opens beside a group row. A test reads it.
        internal ListGroupedSearchCard Card => card;

        // The row of an item, or null when the list has not shown it. The list builds its rows again each time it shows.
        public Control? RowOf(PickerItem item) => allRows.FirstOrDefault(row => ReferenceEquals(row.Item, item))?.Visual;

        // The state of a group: open or closed, as the user sees it.
        public bool IsOpen(PickerGroup group) => !Collapsible || !group.HasHeader || Searching || StartsOpen(group) != flipped.Contains(group);

        // A group starts open when it is small and has a row that can be picked.
        private bool StartsOpen(PickerGroup group) => group.Items.Count <= CollapseFrom && group.HasEnabledItems;

        internal bool Searching => !string.IsNullOrEmpty(SearchText);

        // The group of the highlighted row when it is a header, else null.
        internal PickerGroup? HighlightedHeader
        {
            get
            {
                if (highlighted >= 0 && highlighted < rows.Count && rows[highlighted].Item == null)
                    return rows[highlighted].Group;

                return null;
            }
        }

        // A header row opens a card beside it, and the search shows no header.
        internal bool OpensBeside(PickerGroup group) => GroupsOpenBeside && group.HasHeader;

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
                PART_Search.Focus();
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
            BuildRows();
            Refilter();
        }

        private void Refilter()
        {
            card.Close();
            ShowRows();
            keys.Reset(FirstStart());
        }

        private void RefilterKeepingHeader(PickerGroup group)
        {
            ShowRows();
            var start = rows.FindIndex(row => row.Item == null && row.Group == group);
            keys.Reset(start < 0 ? FirstStart() : start);
        }

        private void BuildRows()
        {
            PART_Entries.Children.Clear();
            allRows.Clear();

            var build = ListGroupedSearchRows.For(this);
            foreach (var group in Groups ?? Array.Empty<PickerGroup>())
            {
                if (OpensBeside(group))
                {
                    Add(new RowRef(group, null, build.GroupRowOpensBeside(group), null));
                }
                else if (group.HasHeader)
                {
                    var chevron = build.ChevronOf(group);
                    Add(new RowRef(group, null, build.HeaderRow(group, chevron), chevron));
                }

                foreach (var item in group.Items)
                    Add(new RowRef(group, item, build.ItemRow(item), null));
            }
        }

        // A header shows when its group has a match. An item shows when it matches and its group is open.
        // A group that opens beside its row shows its row, or only its matching items while the list searches.
        private void ShowRows()
        {
            ClearHighlight();
            rows.Clear();

            var shown = 0;
            foreach (var groupRows in allRows.GroupBy(row => row.Group))
            {
                var beside = OpensBeside(groupRows.Key);
                var headerShows = !Searching || groupRows.Any(row => row.Item != null && Matches(row.Item));
                var isOpen = IsOpen(groupRows.Key);
                if (headerShows)
                    shown++;

                foreach (var row in groupRows)
                {
                    var isVisible = headerShows;
                    if (beside && row.Item == null)
                        isVisible = !Searching;
                    else if (beside)
                        isVisible = Searching && Matches(row.Item!);
                    else if (row.Item != null)
                        isVisible = headerShows && isOpen && Matches(row.Item);

                    row.Visual.IsVisible = isVisible;
                    if (row.Chevron != null)
                        row.Chevron.IsOpen = isOpen;
                    if (isVisible)
                        rows.Add(row);
                }
            }

            PART_NoMatch.IsVisible = Searching && shown == 0;
        }

        private bool Matches(PickerItem item) => !Searching || SearchRules.Matches(SearchText, item.Text);

        private void ClearHighlight()
        {
            if (highlighted >= 0 && highlighted < rows.Count)
                rows[highlighted].Visual.Classes.Set("highlighted", false);

            highlighted = -1;
        }

        // The first row that can be picked, else the first header.
        private int FirstStart()
        {
            var start = rows.FindIndex(row => row.Item is { IsEnabled: true });
            return start < 0 && rows.Count > 0 ? 0 : start;
        }

        // The handlers find the index of the row in the visible rows at the time of the event.
        private void Add(RowRef row)
        {
            allRows.Add(row);
            PART_Entries.Children.Add(row.Visual);
            row.Visual.PointerEntered += (_, _) =>
            {
                var index = rows.IndexOf(row);
                if (IsUsable(index))
                    Highlight(index);

                ScheduleCard(row);
            };
            row.Visual.PointerExited += (_, _) => card.CancelPending();

            // A press opens the card at once, so a drag to a row of the card and the release pick it (see PopupPressDrag).
            row.Visual.PointerPressed += (_, e) =>
            {
                if (row.Item == null && OpensBeside(row.Group) && e.GetCurrentPoint(row.Visual).Properties.IsLeftButtonPressed)
                    OpenCard(row);
            };
            row.Visual.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton == MouseButton.Left && TryActivateRow(row))
                    e.Handled = true;
            };
            row.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) =>
            {
                if (TryActivateRow(row))
                    e.Handled = true;
            });
        }

        // A click and the release of a press and drag run a row that is usable.
        private bool TryActivateRow(RowRef row)
        {
            var index = rows.IndexOf(row);
            if (!IsUsable(index))
                return false;

            Activate(index);
            return true;
        }

        // A hover on a group row opens its card after the delay. A hover on another row closes the open card after the delay.
        private void ScheduleCard(RowRef row)
        {
            if (!GroupsOpenBeside)
                return;

            if (row.Item == null && OpensBeside(row.Group))
                card.ScheduleOpen(row.Group, row.Visual);
            else
                card.ScheduleClose();
        }

        private void OpenCard(RowRef row)
        {
            var index = rows.IndexOf(row);
            if (index < 0)
                return;

            Highlight(index);
            card.Open(row.Group, row.Visual);
        }

        // Opens the card of the highlighted group row and highlights its first row. Enter and Right use it.
        internal void OpenCardFromKeys()
        {
            if (highlighted < 0 || highlighted >= rows.Count)
                return;

            var row = rows[highlighted];
            if (row.Item != null || !OpensBeside(row.Group))
                return;

            OpenCard(row);
            card.HighlightFirst();
        }

        // A pick in the list or in its card. The popup chain sees the pick first, because a handler of Picked can close the popup that holds the list.
        internal void Pick(PickerGroup group, PickerItem item)
        {
            PopupClose.RaisePicked(this);
            Picked?.Invoke(this, new PickerPickedEventArgs(group, item));
        }

        // A header and a row that is enabled can be highlighted, clicked and picked. A row that is not enabled cannot.
        // A group row that opens beside can always be highlighted.
        private bool IsUsable(int index)
        {
            if (index < 0 || index >= rows.Count)
                return false;

            var row = rows[index];
            if (row.Item != null)
                return row.Item.IsEnabled;

            return Collapsible || OpensBeside(row.Group);
        }

        private void ScrollToHighlight()
        {
            if (highlighted >= 0)
                rows[highlighted].Visual.BringIntoView();
        }

        private void Highlight(int index)
        {
            if (highlighted >= 0 && highlighted < rows.Count)
                rows[highlighted].Visual.Classes.Set("highlighted", false);

            highlighted = index;
            if (highlighted < 0)
                return;

            rows[highlighted].Visual.Classes.Set("highlighted", true);
        }

        // A header opens or closes its group. A group row opens its card. A row is picked.
        private void Activate(int index)
        {
            if (index < 0 || index >= rows.Count)
                return;

            var row = rows[index];
            if (row.Item is { IsEnabled: false })
                return;

            if (row.Item == null && OpensBeside(row.Group))
            {
                OpenCard(row);
                return;
            }

            if (row.Item == null)
            {
                Toggle(row.Group);
                return;
            }

            Pick(row.Group, row.Item);
        }

        int IPickerRows.Count => rows.Count;

        int IPickerRows.Highlighted => highlighted;

        bool IPickerRows.Searching => Searching;

        bool IPickerRows.IsUsable(int index) => IsUsable(index);

        void IPickerRows.Highlight(int index)
        {
            Highlight(index);
            ScrollToHighlight();
        }

        void IPickerRows.ClearSearch() => SearchText = string.Empty;

        // Enter is used even on a row that does nothing. Enter on a group row opens its card with its first row highlighted.
        bool IPickerRows.TryActivate(int index)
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
