// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Input;
using CMiX.UI.Scroll;
using CMiX.UI.Search;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls.Pickers;

// A list of groups, with a search field above it when ShowsSearch is true. A header only names its group.
// ListGroupedSearchKeys holds the keys and ListGroupedSearchEntries builds the entries.
public partial class ListGroupedSearch : UserControl, IPickerEntries
{
    // Group is the group of the list that holds the entry. A header entry has no Item.
    private sealed record EntryRef(PickerGroup Group, PickerItem? Item, ContentControl Visual);

    // Every entry of the groups, built once per Groups. A search only shows or hides them.
    private readonly List<EntryRef> allEntries = [];

    // The visible entries, in order. The keys and the highlight use their index.
    private readonly List<EntryRef> entries = [];
    private readonly PickerKeys keys;
    private readonly ListGroupedSearchKeys groupKeys;
    private int highlighted = -1;

    // The entry whose group shows in place of Groups, or null. The search text of Groups comes back when the group closes.
    private PickerItem? openedItem;
    private string searchTextOfGroups = string.Empty;

    // The place of the pointer at its last move over the list, or null.
    private Point? pointerAt;

    static ListGroupedSearch()
    {
        GroupsProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.OnGroupsChanged());
        SearchTextProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.RefilterIfAttached());
        ShowsSearchProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.Focusable = !list.ShowsSearch);
        SelectedValueProperty.Changed.AddClassHandler<ListGroupedSearch>((list, _) => list.MarkSelected());
    }

    public ListGroupedSearch()
    {
        keys = new PickerKeys(this);
        groupKeys = new ListGroupedSearchKeys(this, keys);
        InitializeComponent();
        PART_Search.KeyDown += groupKeys.OnEntryKeyDown;
        KeyDown += groupKeys.OnListKeyDown;
        AddHandler(KeyDownEvent, groupKeys.OnPreviewKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, groupKeys.OnPreviewKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerMovedEvent, (_, e) => pointerAt = e.GetPosition(this), RoutingStrategies.Tunnel, handledEventsToo: true);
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

    // False hides the search field. Then the list takes the focus and the keys of the entries, and a typed letter does nothing.
    public static readonly StyledProperty<bool> ShowsSearchProperty =
        AvaloniaProperty.Register<ListGroupedSearch, bool>(nameof(ShowsSearch), true);

    public bool ShowsSearch
    {
        get => GetValue(ShowsSearchProperty);
        set => SetValue(ShowsSearchProperty, value);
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

    // The color of the kind icon of an entry, from the Kind of the group. The icon has the color of its text when it gives null.
    public Func<object?, IBrush?>? KindIconBrush { get; set; }

    // True: a pick with Ctrl raises Picked and leaves the popup open. False (the default): every pick closes the popup.
    public bool StaysOpenWithControl { get; set; }

    // Gives the line that shows when a search of Groups finds no entry, from the search text. The line is No match when it gives null.
    public Func<string, string?>? NoMatchText { get; set; }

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

    // The highlight moved, or the list has other entries.
    public event EventHandler? HighlightChanged;

    // The text of the visible entries, in order: a header gives its text, and an entry gives its text. A test reads them.
    public IReadOnlyList<string> VisibleTexts => entries.Select(entry => entry.Item?.Text ?? entry.Group.Header).ToList();

    // The entry whose group the list shows now, or null.
    public PickerItem? OpenedItem => openedItem;

    internal IEnumerable<PickerGroup> ShownGroups
    {
        get
        {
            if (openedItem?.Group is { } group)
                return [group];

            return Groups ?? [];
        }
    }

    // The index of the highlighted entry in the visible entries, or -1.
    public int HighlightedIndex => highlighted;

    // Null on a header, and when no entry is highlighted.
    public PickerItem? HighlightedItem => highlighted >= 0 && highlighted < entries.Count ? entries[highlighted].Item : null;

    public IReadOnlyList<ContentControl> EntryVisuals => entries.Select(entry => entry.Visual).ToList();

    // The list keeps the search field while it builds its entries again, so a mark on it holds.
    public Control SearchField => PART_Search;

    // The entry of an item, or null when the list has not shown it. The list builds its entries again each time it shows.
    public Control? EntryOf(PickerItem item) => allEntries.FirstOrDefault(entry => ReferenceEquals(entry.Item, item))?.Visual;

    // The header of a group, or null when the group has no header.
    public Control? EntryOf(PickerGroup group) => allEntries.FirstOrDefault(entry => entry.Item is null && ReferenceEquals(entry.Group, group))?.Visual;

    internal bool Searching => !string.IsNullOrEmpty(SearchText);

    internal void RaiseCancelled() => Cancelled?.Invoke(this, EventArgs.Empty);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Each time the list appears it starts with Groups and without a filter.
        ForgetOpenedItem();
        groupKeys.ForgetEnter();
        SearchText = string.Empty;
        Rebuild();
        if (ShowsSearch)
            PART_Search.FocusWhenShown();
        else
            Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Input);
    }

    private void OnGroupsChanged()
    {
        ForgetOpenedItem();
        RebuildIfAttached();
    }

    private void ForgetOpenedItem()
    {
        openedItem = null;
        PART_Search?.ClearValue(TextBoxSearch.PlaceholderTextProperty);
    }

    // Opens the group of the highlighted entry. False when the entry has no group.
    internal bool TryOpenGroup()
    {
        if (highlighted < 0 || entries[highlighted].Item is not { IsEnabled: true, Group: not null } item)
            return false;

        OpenGroup(item);
        return true;
    }

    // Shows the group of the item in place of Groups. The empty search field shows the name of the entry.
    public void OpenGroup(PickerItem item)
    {
        searchTextOfGroups = SearchText;
        openedItem = item;
        PART_Search.PlaceholderText = item.EnglishText ?? item.Text;
        SearchText = string.Empty;
        PART_Scroll.Offset = default;
        Rebuild();
        TakeFocus();
    }

    // Shows Groups again, with their search text and the highlight on the entry. False when no group is open.
    internal bool TryCloseGroup()
    {
        if (openedItem is not { } item)
            return false;

        ForgetOpenedItem();
        SearchText = searchTextOfGroups;
        PART_Search.MoveCaretToEnd();
        Rebuild();

        // The new entries need a place before the list can scroll to one of them.
        UpdateLayout();
        keys.Reset(entries.FindIndex(entry => ReferenceEquals(entry.Item, item)));
        return true;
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
        ShowEntries();
        keys.Reset(FirstStart());
    }

    private void BuildEntries()
    {
        PART_Entries.Children.Clear();
        allEntries.Clear();

        var build = ListGroupedSearchEntries.For(this);
        foreach (var group in ShownGroups)
        {
            if (group.HasHeader)
                Add(new EntryRef(group, null, build.HeaderEntry(group)));

            foreach (var item in group.Items)
                Add(new EntryRef(group, item, build.EntryOfItem(group, item)));
        }

        MarkSelected();
    }

    private bool IsSelected(EntryRef entry) => entry.Item is not null && SelectedValue is not null && Equals(entry.Item.Value, SelectedValue);

    private void MarkSelected()
    {
        foreach (var entry in allEntries)
            entry.Visual.Classes.Set("selected", IsSelected(entry));
    }

    // With no search every entry shows. A search shows its matches only.
    private void ShowEntries()
    {
        ClearHighlight();
        entries.Clear();

        if (Searching)
        {
            ShowRankedMatches();
            return;
        }

        OrderVisuals([]);
        foreach (var entry in allEntries)
        {
            entry.Visual.IsVisible = true;
            entries.Add(entry);
        }

        ShowEmptyText();
    }

    private void ShowEmptyText()
    {
        PART_NoMatch.IsVisible = false;
        if (entries.Count > 0 || openedItem?.Group?.EmptyText is not { } text)
            return;

        PART_NoMatch.Text = text;
        PART_NoMatch.IsVisible = true;
    }

    // The matches in one level, with no header, the best rank first. The order of the list holds inside one rank.
    // An item of two groups shows once, at its place in the last one. So the Recent group does not change the order.
    private void ShowRankedMatches()
    {
        var shownItems = new HashSet<PickerItem>(ReferenceEqualityComparer.Instance);
        var places = PlacesOfItems();
        var ranked = allEntries
            .Where(entry => entry.Item is not null)
            .Select(entry => (Entry: entry, Rank: RankOf(entry.Item!)))
            .Where(match => match.Rank != SearchRank.None)
            .OrderBy(match => match.Rank)
            .ThenBy(match => places[match.Entry.Item!])
            .Select(match => match.Entry)
            .Where(entry => shownItems.Add(entry.Item!))
            .ToList();

        foreach (var entry in allEntries)
            entry.Visual.IsVisible = false;

        foreach (var entry in ranked)
            entry.Visual.IsVisible = true;

        entries.AddRange(ranked);
        OrderVisuals(ranked);
        PART_NoMatch.IsVisible = ranked.Count == 0;
        if (ranked.Count == 0)
            ShowNoMatchText();
    }

    // The style of the line gives No match.
    private void ShowNoMatchText()
    {
        if (openedItem is null && NoMatchText?.Invoke(SearchText) is { } text)
            PART_NoMatch.Text = text;
        else
            PART_NoMatch.ClearValue(TextBlock.TextProperty);
    }

    private Dictionary<PickerItem, int> PlacesOfItems()
    {
        var places = new Dictionary<PickerItem, int>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < allEntries.Count; i++)
        {
            if (allEntries[i].Item is { } item)
                places[item] = i;
        }

        return places;
    }

    private SearchRank RankOf(PickerItem item) => SearchRules.RankOf(SearchText, item.Text, item.EnglishText, item.Path);

    // Puts the visuals of these entries first in PART_Entries, then the other visuals in the order of allEntries.
    // A move keeps the handlers and the classes of a visual. It drops the pointer over state.
    private void OrderVisuals(IReadOnlyList<EntryRef> first)
    {
        var children = PART_Entries.Children;
        var placed = new HashSet<EntryRef>(ReferenceEqualityComparer.Instance);
        var index = 0;
        foreach (var entry in first.Concat(allEntries))
        {
            if (!placed.Add(entry))
                continue;

            var current = children.IndexOf(entry.Visual);
            if (current != index)
                children.Move(current, index);

            index++;
        }
    }

    private void ClearHighlight()
    {
        if (highlighted >= 0 && highlighted < entries.Count)
            entries[highlighted].Visual.Classes.Set("highlighted", false);

        highlighted = -1;
    }

    // The selected entry when it shows and can be picked.
    // Else the first entry that can be picked, else the first header.
    private int FirstStart()
    {
        var selected = entries.FindIndex(IsSelected);
        if (IsUsable(selected))
            return selected;

        var start = entries.FindIndex(CanStart);
        return start < 0 && entries.Count > 0 ? 0 : start;
    }

    private static bool CanStart(EntryRef entry) => entry.Item is { IsEnabled: true };

    // The handlers find the index of the entry in the visible entries at the time of the event.
    private void Add(EntryRef entry)
    {
        allEntries.Add(entry);
        PART_Entries.Children.Add(entry.Visual);
        entry.Visual.PointerEntered += (_, e) =>
        {
            // An entry that moves under a still pointer gets no highlight.
            if (e.GetPosition(this) == pointerAt)
                return;

            var index = entries.IndexOf(entry);
            if (IsUsable(index))
                Highlight(index);
        };
        entry.Visual.PointerReleased += (_, e) =>
        {
            if (e.Source is Visual source && PopupPressDrag.IsInTrailing(source, entry.Visual))
                return;

            if (e.InitialPressMouseButton == MouseButton.Left && TryActivateEntry(entry, e.KeyModifiers))
                e.Handled = true;
        };
        entry.Visual.AddHandler(PopupPressDrag.PickEvent, (_, e) =>
        {
            if (TryActivateEntry(entry, KeyModifiers.None))
                e.Handled = true;
        });
    }

    // A click and the release of a press and drag run an entry that is usable.
    private bool TryActivateEntry(EntryRef entry, KeyModifiers keyModifiers)
    {
        var index = entries.IndexOf(entry);
        if (!IsUsable(index))
            return false;

        Activate(index, keyModifiers);
        return true;
    }

    // The popup chain sees the pick first, because a handler of Picked can close the popup that holds the list.
    internal void Pick(PickerGroup group, PickerItem item, KeyModifiers keyModifiers)
    {
        var staysOpen = StaysOpenWithControl && keyModifiers.HasFlag(KeyModifiers.Control);
        if (!staysOpen)
            PopupClose.RaisePicked(this);

        Picked?.Invoke(this, new PickerPickedEventArgs(group, item, keyModifiers));
        if (staysOpen)
            TakeFocus();
    }

    // A click on an entry can give the focus to the window, so a list that stays open takes it again.
    private void TakeFocus()
    {
        if (ShowsSearch)
            PART_Search.FocusInput();
        else
            Focus();
    }

    // An item that is enabled can be highlighted, clicked and picked. A header and an item that is not enabled cannot.
    private bool IsUsable(int index)
    {
        if (index < 0 || index >= entries.Count)
            return false;

        return CanStart(entries[index]);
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
        if (highlighted >= 0)
            entries[highlighted].Visual.Classes.Set("highlighted", true);

        HighlightChanged?.Invoke(this, EventArgs.Empty);
    }

    // Picks the item of an entry, or opens its group. A header and an item that is not enabled do nothing.
    private void Activate(int index, KeyModifiers keyModifiers)
    {
        if (index < 0 || index >= entries.Count)
            return;

        var entry = entries[index];
        if (entry.Item is not { IsEnabled: true } item)
            return;

        if (item.Group is null)
            Pick(entry.Group, item, keyModifiers);
        else
            OpenGroup(item);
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

    // Enter is used even on an entry that does nothing.
    bool IPickerEntries.TryActivate(int index, KeyModifiers keyModifiers)
    {
        Activate(index, keyModifiers);
        return true;
    }
}
