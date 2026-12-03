// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Popups;
using CMiX.UI.Scroll;
using CMiX.UI.Search;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Collection
{
    // A list of groups, with a search field above it when ShowsSearch is true. A header shows its row count. A group over CollapseFrom rows starts closed.
    // Right and Left open and close a header, Escape raises Cancelled. PickerKeys holds Down, Up, Home, End, Enter and Escape.
    public partial class ListGroupedSearch : UserControl, IPickerRows
    {
        // A header row has the Chevron of its group, when the list is collapsible.
        private sealed record RowRef(PickerGroup Group, PickerItem? Item, ContentControl Visual, Chevron? Chevron);

        // The tokens of the rows, read once per build.
        private sealed record RowLook(ControlTheme? Theme, double IconSpacing, double ItemIndent)
        {
            // The text of an item starts under the text of its header: after the chevron and its gap, or a step in when there is no chevron.
            public static RowLook Read(ListGroupedSearch list)
            {
                var iconSpacing = ThemeResource.Get(list, "SpacingIcon", 8.0);
                var iconSize = ThemeResource.Get(list, "IconSize", 14.0);
                var itemIndent = ThemeResource.Get(list, "SpacingSM", 4.0);
                if (list.Collapsible)
                    itemIndent = iconSize + iconSpacing;

                return new RowLook(
                    ThemeResource.Find<ControlTheme>(list, "ContentControlRow"),
                    iconSpacing,
                    itemIndent);
            }
        }

        // Every row of the groups, built once per Groups or Collapsible. A search or a toggle only shows or hides them.
        private readonly List<RowRef> allRows = new();

        // The visible rows, in order. The keys and the highlight use their index.
        private readonly List<RowRef> rows = new();
        private readonly HashSet<PickerGroup> flipped = new();
        private readonly PickerKeys keys;
        private int highlighted = -1;

        static ListGroupedSearch()
        {
            GroupsProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RebuildIfAttached());
            SearchTextProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RefilterIfAttached());
            CollapseFromProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RefilterIfAttached());
            CollapsibleProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RebuildIfAttached());
            ShowsSearchProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.Focusable = !list.ShowsSearch);
        }

        public ListGroupedSearch()
        {
            keys = new PickerKeys(this);
            InitializeComponent();
            PART_Search.KeyDown += OnSearchKeyDown;
            KeyDown += OnListKeyDown;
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

        // The row of an item, or null when the list has not shown it. The list builds its rows again each time it shows.
        public Control? RowOf(PickerItem item) => allRows.FirstOrDefault(row => ReferenceEquals(row.Item, item))?.Visual;

        // The state of a group: open or closed, as the user sees it.
        public bool IsOpen(PickerGroup group) => !Collapsible || Searching || StartsOpen(group) != flipped.Contains(group);

        // A group starts open when it is small and has a row that can be picked.
        private bool StartsOpen(PickerGroup group) => group.Items.Count <= CollapseFrom && group.HasEnabledItems;

        private bool Searching => !string.IsNullOrEmpty(SearchText);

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
            PART_Rows.Children.Clear();
            allRows.Clear();

            var look = RowLook.Read(this);
            foreach (var group in Groups ?? Array.Empty<PickerGroup>())
            {
                Add(HeaderRow(group, look));
                foreach (var item in group.Items)
                    Add(new RowRef(group, item, ItemRow(item, look), null));
            }
        }

        // A header shows when its group has a match. An item shows when it matches and its group is open.
        private void ShowRows()
        {
            ClearHighlight();
            rows.Clear();

            var shown = 0;
            foreach (var groupRows in allRows.GroupBy(row => row.Group))
            {
                var headerShows = !Searching || groupRows.Any(row => row.Item != null && Matches(row.Item));
                var isOpen = IsOpen(groupRows.Key);
                if (headerShows)
                    shown++;

                foreach (var row in groupRows)
                {
                    var isVisible = headerShows;
                    if (row.Item != null)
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
            PART_Rows.Children.Add(row.Visual);
            row.Visual.PointerEntered += (_, _) =>
            {
                var index = rows.IndexOf(row);
                if (IsUsable(index))
                    Highlight(index);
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

        private RowRef HeaderRow(PickerGroup group, RowLook look)
        {
            var panel = new DockPanel { HorizontalSpacing = look.IconSpacing };

            // A list that is not collapsible shows the name of the category only.
            Chevron? chevron = null;
            if (Collapsible)
            {
                chevron = new Chevron { IsOpen = IsOpen(group), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
                panel.Children.Add(chevron);
            }

            var brush = KindBrush?.Invoke(group.Kind);
            var iconKey = KindIconKey?.Invoke(group.Kind);
            if (brush != null && iconKey != null)
                panel.Children.Add(new AppIcon { IconKey = iconKey, CategoryBrush = brush, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });

            panel.Children.Add(new TextBlock { Text = group.Header, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });

            var row = Row(panel, look);
            row.Classes.Add("header");
            if (!group.HasEnabledItems)
            {
                row.Classes.Add("dimmed");
                IconState.SetIsMuted(row, true);
            }

            return new RowRef(group, null, row, chevron);
        }

        private ContentControl ItemRow(PickerItem item, RowLook look)
        {
            var panel = new DockPanel { Margin = new Thickness(look.ItemIndent, 0, 0, 0) };
            panel.Children.Add(new TextBlock { Text = item.Text, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });

            var row = Row(panel, look);
            if (!item.IsEnabled)
                row.Classes.Add("disabled");

            return row;
        }

        // A header and a row that is enabled can be highlighted, clicked and picked. A row that is not enabled cannot.
        private bool IsUsable(int index) =>
            index >= 0 && index < rows.Count && (rows[index].Item == null ? Collapsible : rows[index].Item!.IsEnabled);

        // A row has the look of RowItem. The classes row, header, highlighted, disabled and dimmed are for the styles of this list.
        private static ContentControl Row(Control content, RowLook look)
        {
            var row = new ContentControl { Content = content };
            if (look.Theme != null)
                row.Theme = look.Theme;
            row.Classes.Add("row");
            return row;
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

        // A header opens or closes its group. A row is picked.
        private void Activate(int index)
        {
            if (index < 0 || index >= rows.Count)
                return;

            var row = rows[index];
            if (row.Item is { IsEnabled: false })
                return;

            if (row.Item == null)
            {
                Toggle(row.Group);
                return;
            }

            // The popup chain sees the pick first, because a handler of Picked can close the popup that holds the list.
            PopupClose.RaisePicked(this);
            Picked?.Invoke(this, new PickerPickedEventArgs(row.Group, row.Item));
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

        // Enter is used even on a row that does nothing.
        bool IPickerRows.TryActivate(int index)
        {
            Activate(index);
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

        private void Open(PickerGroup group)
        {
            if (!Searching && !IsOpen(group))
                Toggle(group);
        }

        private void Close(PickerGroup group)
        {
            if (!Searching && IsOpen(group))
                Toggle(group);
        }

        // With no search field, the list has the focus and gets the keys of the rows.
        private void OnListKeyDown(object? sender, KeyEventArgs e)
        {
            if (!ShowsSearch)
                OnSearchKeyDown(sender, e);
        }

        private void OnSearchKeyDown(object? sender, KeyEventArgs e)
        {
            var onHeader = highlighted >= 0 && highlighted < rows.Count && rows[highlighted].Item == null;
            switch (e.Key)
            {
                case Key.Right when onHeader && !Searching:
                    Open(rows[highlighted].Group);
                    e.Handled = true;
                    break;

                case Key.Left when onHeader && !Searching:
                    Close(rows[highlighted].Group);
                    e.Handled = true;
                    break;

                // Left with no text leaves the list as Escape does: the panel is a leaf of a tree, and Left goes back to the row.
                case Key.Left or Key.Escape when !Searching:
                    Cancelled?.Invoke(this, EventArgs.Empty);
                    e.Handled = true;
                    break;

                default:
                    keys.OnKeyDown(sender, e);
                    break;
            }
        }
    }
}
