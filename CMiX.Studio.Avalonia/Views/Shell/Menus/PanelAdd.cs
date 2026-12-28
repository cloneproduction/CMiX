// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Language;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Search;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// One panel serves a window: Of gives it from any control of the window.
public sealed class PanelAdd
{
    // The title of the panel in the tree.
    public static string Title => UiText.Of("Add");

    // The header of the group of the last adds, at the top of an Add popup.
    public static string RecentHeader => UiText.Of("Recent");

    // The one panel of a window, on the window.
    private static readonly AttachedProperty<PanelAdd?> PanelProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, PanelAdd?>("Panel", typeof(PanelAdd));

    // The history of the last adds, on the window. An Add popup of a window without it shows no Recent group.
    public static readonly AttachedProperty<RecentAddsState?> RecentAddsProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, RecentAddsState?>("RecentAdds", typeof(PanelAdd));

    private readonly Flyout flyout = new() { ShowMode = FlyoutShowMode.Standard };
    private PopupAnchoring? anchoring;
    private readonly PopupCard card = new() { Classes = { "entries" } };
    private readonly ListGroupedSearch list = new() { VisibleEntries = 16 };
    private readonly CategoryToneConverter tone = new();
    private RecentAddsState? recentAdds;
    private PanelAddOptions options = new(null);

    private PanelAdd()
    {
        card.Content = list;
        flyout.Content = card;

        PopupClose.SetClosesOnPointerAway(flyout, false);

        list.Picked += OnPicked;
        list.Cancelled += (_, _) => Close();
        list.AttachedToVisualTree += (_, _) => MarkAnchor();
    }

    // The panel of the window of a control. It is made on the first use. Null when the control is not in a window.
    // A control in a popup gives the panel of the window that opened the popup.
    public static PanelAdd? Of(Control control)
    {
        if (WindowOf(control) is not { } window)
            return null;

        if (window.GetValue(PanelProperty) is { } panel)
            return panel;

        panel = new PanelAdd();
        window.SetValue(PanelProperty, panel);
        return panel;
    }

    // The history of the window of a control, as Of finds the panel. Null when the window has none.
    public static RecentAddsState? RecentAddsOf(Control control) => WindowOf(control)?.GetValue(RecentAddsProperty);

    private static TopLevel? WindowOf(Control control)
    {
        var topLevel = TopLevel.GetTopLevel(control);
        while (topLevel is PopupRoot { ParentTopLevel: { } parent })
            topLevel = parent;

        return topLevel;
    }

    // The groups with the Recent group first: the items of the last adds that the groups hold, newest first.
    // Its items are the items of their own groups, so a search shows each one once. No Recent group when no item fits.
    internal static IReadOnlyList<PickerGroup> WithRecentFirst(IReadOnlyList<PickerGroup> groups, RecentAddsState? recentAdds, Func<PickerItem, string?> idOf)
    {
        if (recentAdds is null)
            return groups;

        var itemsById = new Dictionary<string, PickerItem>();
        foreach (var item in groups.SelectMany(group => group.Items))
        {
            if (idOf(item) is { } id)
                itemsById.TryAdd(id, item);
        }

        var ids = recentAdds.IdsAmong(itemsById.Keys.ToHashSet());
        if (ids.Count == 0)
            return groups;

        var recent = new PickerGroup(RecentHeader, ids.Select(id => itemsById[id]).ToList());
        return [recent, .. groups];
    }

    public bool IsOpen => flyout.IsOpen;

    public bool HasSearchText => list.SearchText.Length > 0;

    // They run before the search field gets the key.
    public IList<KeyBinding> KeyBindings => list.KeyBindings;

    // The add of the highlighted entry. Null when no entry is highlighted.
    public TreeAdd? HighlightedAdd => list.HighlightedItem?.Value as TreeAdd;

    public event EventHandler? Opened
    {
        add => flyout.Opened += value;
        remove => flyout.Opened -= value;
    }

    public event EventHandler? Closed
    {
        add => flyout.Closed += value;
        remove => flyout.Closed -= value;
    }

    public event EventHandler? HighlightChanged
    {
        add => list.HighlightChanged += value;
        remove => list.HighlightChanged -= value;
    }

    // For the tests.
    internal PopupAnchoring? Anchoring => anchoring;
    internal Control? Target => flyout.Target;
    internal ListGroupedSearch List => list;
    internal PopupCard Card => card;
    internal string? ShownTitle => PopupTitle.GetText(card);

    // The entry that goes under the pointer: the search field.
    internal Control? AnchorEntry => SearchField;

    private Control SearchField => list.SearchField;

    // The entries are new each time the list shows, so the anchor is marked again then.
    private void MarkAnchor()
    {
        var anchor = hasAnchorEntry ? AnchorEntry : null;
        foreach (var entry in list.EntryVisuals)
            MenuAnchor.SetIsAnchor(entry, entry == anchor);

        if (SearchField is { } search)
            MenuAnchor.SetIsAnchor(search, search == anchor);
    }

    // Opens the panel at a place of PopupAnchoring. The place and the anchor hold while the panel is open.
    // Only UnderCursor has an anchor entry: under a button, no entry goes on the button.
    public void Open(PopupPlace place, PopupAnchor anchor, IReadOnlyList<TreeAddGroup> groups, PanelAddOptions openOptions)
    {
        if (anchor.Target is not { } target || !Prepare(target, groups, openOptions.Title))
            return;

        options = openOptions;
        list.ShowsSearch = options.ShowsSearch;
        list.StaysOpenWithControl = options.StaysOpenWithControl;
        hasAnchorEntry = place == PopupPlace.UnderCursor;
        anchoring = PopupAnchoring.Use(flyout, place, anchor);

        ShowAt(target);
    }

    private bool Prepare(Control scope, IReadOnlyList<TreeAddGroup> groups, string? header)
    {
        var everyAdd = ItemsOf(groups).ToList();
        if (!everyAdd.Any(HasPlace))
            return false;

        Close();

        PopupTitle.SetText(card, header);
        list.Width = TreeResources.Read<double>(scope, "AddPanelWidth", 240);
        list.KindIconKey = IconKeyOf;
        list.KindIconBrush = kind => IconBrushOf(tone, kind);
        recentAdds = RecentAddsOf(scope);
        ShowItems(everyAdd);
        return true;
    }

    private void ShowItems(IReadOnlyList<PickerItem> everyAdd)
    {
        list.NoMatchText = text => ReasonOf(text, everyAdd);
        list.Groups = WithRecentFirst([new PickerGroup(string.Empty, everyAdd.Where(HasPlace).ToList())], recentAdds, IdOf);
    }

    // Shows other groups in the open panel, with an empty search field. The list of the existing items stays when it is open.
    public void ShowGroups(IReadOnlyList<TreeAddGroup> groups)
    {
        var opened = list.OpenedItem;
        ShowItems(ItemsOf(groups).ToList());
        list.SearchText = string.Empty;
        if (opened is null)
            return;

        var item = list.Groups!.SelectMany(group => group.Items).FirstOrDefault(item => IdOf(item) == IdOf(opened));
        if (item is not null)
            list.OpenGroup(item);
    }

    // True when the panel marks an entry to go on the point (see AnchorEntry).
    private bool hasAnchorEntry = true;

    private void ShowAt(Control anchor)
    {
        if (anchor.TryFindResource("FlyoutPresenterCard", out var theme) && theme is ControlTheme presenterTheme)
            flyout.FlyoutPresenterTheme = presenterTheme;

        flyout.ShowAt(anchor);
    }

    public void Close()
    {
        if (!flyout.IsOpen)
            return;

        flyout.Hide();
    }

    private void OnPicked(object? sender, PickerPickedEventArgs e)
    {
        if (e.Item.Value is not TreeAdd add)
            return;

        // An existing item is remembered as the entry that opened its list: Existing Camera, not Camera.001.
        if (IdOf(list.OpenedItem ?? e.Item) is { } id)
            recentAdds?.Remember(id);

        if (list.StaysOpenWithControl && e.KeyModifiers.HasFlag(KeyModifiers.Control))
            options.Add(add);
        else
            CloseThenAdd(add);
    }

    // Posted so the popup is gone before the lists change.
    private void CloseThenAdd(TreeAdd add)
    {
        var doAdd = options.Add;
        Close();
        Dispatcher.UIThread.Post(() => doAdd(add));
    }

    // The basic adds in their order, then every other add from A to Z by its shown name.
    private static IEnumerable<PickerItem> ItemsOf(IReadOnlyList<TreeAddGroup> groups)
    {
        var basics = groups.Where(group => group.IsBasic).SelectMany(group => DirectAddsOf(group).Concat(OpenersOf(group)));
        var others = groups.Where(group => !group.IsBasic).SelectMany(group => DirectAddsOf(group).Concat(HeldAddsOf(group)))
            .OrderBy(item => item.Text, UiText.Order());

        return basics.Concat(others);
    }

    private static bool HasPlace(PickerItem item) => item.Value is TreeAdd { Enabled: true };

    // What to select for the best match that has no place at the target. Null when there is none.
    private static string? ReasonOf(string search, IEnumerable<PickerItem> items) =>
        items
            .Where(item => !HasPlace(item))
            .Select(item => (Add: (TreeAdd)item.Value!, Rank: SearchRules.RankOf(search, item.Text, item.EnglishText, item.Path)))
            .Where(match => match.Rank != SearchRank.None)
            .OrderBy(match => match.Rank)
            .Select(match => TreeAddText.SelectFirst(match.Add))
            .FirstOrDefault(reason => reason is not null);

    // The adds that the group holds itself. Their label is the header of the group.
    private static IEnumerable<PickerItem> DirectAddsOf(TreeAddGroup group) =>
        group.Items.Where(item => item.Group is null).Select(item => ItemOf(item, group, group));

    // The adds in the groups inside the group, for example its categories. Their label is the header of that inner group.
    private static IEnumerable<PickerItem> HeldAddsOf(TreeAddGroup group) =>
        group.Items.Select(item => item.Group).OfType<TreeAddGroup>()
            .SelectMany(inner => inner.Leaves.Select(item => ItemOf(item, group, inner)));

    // The entries that open the group that they hold: Existing Entity, Existing Camera and Existing Light.
    private static IEnumerable<PickerItem> OpenersOf(TreeAddGroup group) =>
        group.Items.Where(item => item.Group is not null)
            .Select(item => ItemOf(item, group, group) with { TypeLabel = null, Group = ExistingItemsOf(item.Group!) });

    // The existing items from A to Z. The label of an item is the name of a scene that holds it.
    private static PickerGroup ExistingItemsOf(TreeAddGroup group)
    {
        var items = group.Items.Select(ExistingItemOf).OrderBy(item => item.Text, UiText.Order()).ThenBy(item => item.TypeLabel, UiText.Order());
        return new PickerGroup(string.Empty, items.ToList()) { EmptyText = group.EmptyText };
    }

    private static PickerItem ExistingItemOf(TreeAdd add) =>
        new(add.Header, add)
        {
            EnglishText = add.EnglishHeader,
            Path = AddSearchPath.Of(ItemNames.Of(add.Scene), add.Scene?.Name.Value ?? string.Empty),
            TypeLabel = ItemNames.Of(add.Scene),
            Kind = KindOf(add)
        };

    private static PickerItem ItemOf(TreeAdd add, TreeAddGroup top, TreeAddGroup nearest) =>
        new(add.Header, add)
        {
            EnglishText = add.EnglishHeader,
            Path = AddSearchPath.Of(top.Header, nearest.Header, top.EnglishHeader, nearest.EnglishHeader),
            TypeLabel = nearest.Header,
            Kind = KindOf(add)
        };

    // A type with a line in TreeKinds has the icon of its row in the tree. Every other type has the icon of its category.
    private static object? KindOf(TreeAdd add)
    {
        if (add.Type is { } type && TreeKinds.Of(type) is { } kind)
            return kind;

        return add.Category;
    }

    private static TreeCategory? CategoryOf(object? kind)
    {
        if (kind is TreeKind treeKind)
            return treeKind.Category;

        return kind as TreeCategory?;
    }

    private static string? IdOf(PickerItem item)
    {
        if (item.Value is TreeAdd add)
            return add.Id;

        return null;
    }

    // The same icons as the kind squares of a collapsed entry, so the two never drift apart.
    internal static string? IconKeyOf(object? kind)
    {
        if (kind is TreeKind treeKind)
            return treeKind.IconKey;

        if (kind is not TreeCategory category)
            return null;

        return TreeIcons.OfCategory(category);
    }

    // The brush of the icon of a kind, as the tree draws it: the KindSelected tone of its category.
    internal static IBrush? IconBrushOf(CategoryToneConverter tone, object? kind)
    {
        if (CategoryOf(kind) is not { } category)
            return null;

        return tone.Convert(category, typeof(IBrush), nameof(ToneRole.KindSelected), CultureInfo.InvariantCulture) as IBrush;
    }
}
