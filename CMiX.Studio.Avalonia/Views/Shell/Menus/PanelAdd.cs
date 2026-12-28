// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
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

        var recent = new PickerGroup(RecentHeader, ids.Select(id => itemsById[id]).ToList()) { RanksFirst = true };
        return [recent, .. groups];
    }

    public bool IsOpen => flyout.IsOpen;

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
    public void Open(PopupPlace place, PopupAnchor anchor, IReadOnlyList<TreeAddGroup> groups, PanelAddOptions options)
    {
        if (anchor.Target is not { } target || !Prepare(target, groups, options.Title))
            return;

        list.ShowsSearch = options.ShowsSearch;
        hasAnchorEntry = place == PopupPlace.UnderCursor;
        anchoring = PopupAnchoring.Use(flyout, place, anchor);

        ShowAt(target);
    }

    private bool Prepare(Control scope, IReadOnlyList<TreeAddGroup> groups, string? header)
    {
        var shown = groups.Where(group => group.Leaves.Any(item => item.Enabled)).ToList();
        if (shown.Count == 0)
            return false;

        Close();

        PopupTitle.SetText(card, header);
        list.Width = TreeResources.Read<double>(scope, "AddPanelWidth", 240);
        list.KindIconKey = IconKeyOf;
        list.KindIconBrush = kind => IconBrushOf(tone, kind);
        recentAdds = RecentAddsOf(scope);
        var groupsShown = shown.SelectMany(group => ToPickers(group, showsType: shown.Count > 1)).ToList();
        list.Groups = WithRecentFirst(groupsShown, recentAdds, IdOf);
        return true;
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
        var add = e.Item.Value as TreeAdd;
        if (add is not null)
            recentAdds?.Remember(add.Id);

        Close();

        // Posted so the popup is gone before the lists change.
        Dispatcher.UIThread.Post(() => add?.Execute?.Invoke());
    }

    // A group gives its header, its adds, then one sub header per item that holds a group. An add that the target cannot take is left out.
    // A group with no header gives its categories as top headers. The type label shows when the panel shows more than one top group.
    private static IEnumerable<PickerGroup> ToPickers(TreeAddGroup group, bool showsType)
    {
        if (string.IsNullOrEmpty(group.Header))
            return CategoriesOf(group, showsType);

        var typeLabel = showsType ? group.Header : null;
        var subs = new List<PickerGroup>();
        foreach (var holder in group.Items.Where(item => item.Group is not null))
        {
            var adds = AddsOf(holder.Group!.Leaves, [group.Header, holder.Group.Header, group.EnglishHeader, holder.Group.EnglishHeader], typeLabel);
            if (adds.Count > 0)
                subs.Add(new PickerGroup(holder.Group.Header, adds, group.Category) { IsSub = true });
        }

        var topAdds = AddsOf(group.Items, [group.Header, group.EnglishHeader], typeLabel);
        if (topAdds.Count == 0 && subs.Count == 0)
            return [];

        return [new PickerGroup(group.Header, topAdds, group.Category), .. subs];
    }

    // The adds of a group with no header, then one top header per item that holds a group.
    private static List<PickerGroup> CategoriesOf(TreeAddGroup group, bool showsType)
    {
        var pickers = new List<PickerGroup>();
        var adds = AddsOf(group.Items, headers: [], typeLabel: null);
        if (adds.Count > 0)
            pickers.Add(new PickerGroup(string.Empty, adds, group.Category));

        foreach (var holder in group.Items.Where(item => item.Group is not null))
        {
            var header = holder.Group!.Header;
            var categoryAdds = AddsOf(holder.Group.Leaves, [header, holder.Group.EnglishHeader], showsType ? header : null);
            if (categoryAdds.Count > 0)
                pickers.Add(new PickerGroup(header, categoryAdds, group.Category));
        }

        return pickers;
    }

    private static string? IdOf(PickerItem item)
    {
        if (item.Value is TreeAdd add)
            return add.Id;

        return null;
    }

    // The items that add something and that the target can take. The headers are the names above them, in the two languages.
    private static List<PickerItem> AddsOf(IEnumerable<TreeAdd> items, IReadOnlyList<string> headers, string? typeLabel) =>
        items
            .Where(item => item.Group is null && item.Enabled)
            .Select(item => new PickerItem(item.Header, item) { EnglishText = item.EnglishHeader, Path = AddSearchPath.Of(headers), TypeLabel = typeLabel })
            .ToList();

    // The same icons as the kind squares of a collapsed entry, so the two never drift apart.
    internal static string? IconKeyOf(object? kind)
    {
        if (kind is not TreeCategory category)
            return null;

        return TreeIcons.OfCategory(category);
    }

    // The brush of the icon of a kind, as the tree draws it: the KindSelected tone of its category.
    internal static IBrush? IconBrushOf(CategoryToneConverter tone, object? kind)
    {
        if (kind is not TreeCategory category)
            return null;

        return tone.Convert(category, typeof(IBrush), nameof(ToneRole.KindSelected), CultureInfo.InvariantCulture) as IBrush;
    }
}
