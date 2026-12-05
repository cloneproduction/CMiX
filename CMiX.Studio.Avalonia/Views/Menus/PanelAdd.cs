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
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // Beside an entry, the search field lines up with the entry, so the pointer moves only a little.
    public sealed class PanelAdd
    {
        // The title of the panel in the tree.
        public const string Title = "Add";

        private readonly Flyout flyout = new() { ShowMode = FlyoutShowMode.Standard };
        private PopupAnchoring? anchoring;
        private readonly PopupCard card = new() { Classes = { "entries" } };
        private readonly ListGroupedSearch list = new() { Collapsible = false, GroupsOpenBeside = true };
        private readonly Dictionary<TreeCategory, IBrush?> brushes = new();
        private readonly CategoryToneConverter tone = new();

        // The Id of the add that the user picked last. A tree has one panel, so the panel keeps it for that tree, for the session.
        private string? lastPickedId;

        public PanelAdd()
        {
            card.Content = list;
            flyout.Content = card;

            PopupClose.SetClosesOnPointerAway(flyout, false);

            list.Picked += OnPicked;
            list.Cancelled += (_, _) => Close();
            list.AttachedToVisualTree += (_, _) => MarkAnchor();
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
        internal ListGroupedSearch List => list;
        internal PopupCard Card => card;
        internal string? ShownTitle => PopupTitle.GetText(card);

        // The entry that goes under the pointer: the entry of the add picked last, else the search field (D1).
        // An add of a submenu gives the entry of its group, as Blender does.
        // The list builds its entries each time it shows, so the entry is known only while the panel is open.
        internal Control? AnchorEntry
        {
            get
            {
                var group = (list.Groups ?? Enumerable.Empty<PickerGroup>()).FirstOrDefault(candidate => candidate.Items.Any(IsPickedLast));
                if (group == null)
                    return SearchField;

                Control? entry;
                if (group.HasHeader)
                    entry = list.EntryOf(group);
                else
                    entry = list.EntryOf(group.Items.First(IsPickedLast));

                return entry ?? SearchField;
            }
        }

        private bool IsPickedLast(PickerItem item) => item.Value is TreeAdd add && add.Id == lastPickedId;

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
        // Only UnderCursor has an anchor entry: under a button, no entry goes on the button. Beside an entry, the search field goes on the entry.
        public void Open(PopupPlace place, PopupAnchor anchor, IReadOnlyList<TreeAddGroup> groups, PanelAddOptions options)
        {
            if (anchor.Target is not { } target || !Prepare(target, groups, options.Title))
                return;

            list.ShowsSearch = options.ShowsSearch;
            hasAnchorEntry = place == PopupPlace.UnderCursor;
            PopupTip.SetShows(flyout, options.ShowsTip);
            anchoring = PopupAnchoring.Use(flyout, place, anchor);

            ShowAt(target, options.PassThrough);
        }

        private bool Prepare(Control scope, IReadOnlyList<TreeAddGroup> groups, string? header)
        {
            if (!groups.Any(group => group.Items.Any(item => item.Enabled)))
                return false;

            Close();

            PopupTitle.SetText(card, header);
            list.Width = TreeResources.Read<double>(scope, "AddPanelWidth", 200);
            list.KindBrush = kind => BrushOf(scope, kind);
            list.KindIconKey = IconKeyOf;
            list.Groups = groups.Select(ToPicker).ToList();
            return true;
        }

        // True when the panel marks an entry to go on the point (see AnchorEntry).
        private bool hasAnchorEntry = true;

        // The pass through keeps the pointer on the menu that opened the panel, in the overlay mode of the popups.
        private void ShowAt(Control anchor, IInputElement? passThrough)
        {
            if (anchor.TryFindResource("FlyoutPresenterCard", out var theme) && theme is ControlTheme presenterTheme)
                flyout.FlyoutPresenterTheme = presenterTheme;

            flyout.OverlayInputPassThroughElement = passThrough;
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
            lastPickedId = add?.Id;
            Close();

            // Posted so the popup is gone before the lists change.
            Dispatcher.UIThread.Post(() => add?.Execute?.Invoke());
        }

        // An add that the target cannot take shows greyed, so the panel has the same entries for every target.
        // A group of one add has no header, so the add shows at the top and not in a submenu.
        private static PickerGroup ToPicker(TreeAddGroup group)
        {
            var items = group.Items.Select(item => new PickerItem(item.Header, item, item.Enabled)).ToList();
            var header = group.Header;
            if (items.Count == 1)
                header = string.Empty;

            return new PickerGroup(header, items, group.Category);
        }

        // The same palette as the kind squares of a collapsed entry, so the two never drift apart.
        internal static string? IconKeyOf(object? kind)
        {
            if (kind is not TreeCategory category)
                return null;

            return TreeIcons.OfCategory(category);
        }

        private IBrush? BrushOf(Control scope, object? kind)
        {
            if (kind is not TreeCategory category)
                return null;

            if (!brushes.TryGetValue(category, out var brush))
            {
                brush = KindBrushOf(tone, category);
                brushes[category] = brush;
            }

            return brush;
        }

        internal static IBrush? KindBrushOf(CategoryToneConverter tone, TreeCategory category) =>
            tone.Convert(new KindCount(category, 0), typeof(IBrush), nameof(ToneRole.KindSelected), System.Globalization.CultureInfo.InvariantCulture) as IBrush;
    }
}
