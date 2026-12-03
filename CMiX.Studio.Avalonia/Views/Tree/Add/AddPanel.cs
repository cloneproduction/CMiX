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
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Add;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Menus;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views
{
    // Beside a row, the search field lines up with the row, so the pointer moves only a little.
    public sealed class AddPanel
    {
        // The title of the panel in the tree.
        public const string Title = "Add";

        private readonly Flyout flyout = new() { ShowMode = FlyoutShowMode.Standard };
        private PopupAnchoring? anchoring;
        private readonly PopupCard card = new() { Classes = { "rows" } };
        private readonly ListGroupedSearch list = new() { Collapsible = false };
        private readonly Dictionary<TreeCategory, IBrush?> brushes = new();
        private readonly Converters.CategoryToneConverter tone = new();
        private bool closedByCode;

        // The Id of the add that the user picked last. A tree has one panel, so the panel keeps it for that tree, for the session.
        private string? lastPickedId;

        public AddPanel()
        {
            card.Content = list;
            flyout.Content = card;

            PopupClose.SetClosesOnPointerAway(flyout, false);

            flyout.Closed += OnFlyoutClosed;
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

        public event EventHandler? Picked;

        // Not raised when the code, Escape or a pick closes the panel.
        public event EventHandler? Dismissed;

        // For the tests.
        internal PopupAnchoring? Anchoring => anchoring;
        internal ListGroupedSearch List => list;
        internal PopupCard Card => card;
        internal string? ShownTitle => PopupTitle.GetText(card);

        // The row that goes under the pointer: the row of the add picked last, else the search field (D1).
        // The list builds its rows each time it shows, so the row is known only while the panel is open.
        internal Control? AnchorRow
        {
            get
            {
                var picked = (list.Groups ?? Enumerable.Empty<PickerGroup>())
                    .SelectMany(group => group.Items)
                    .FirstOrDefault(item => item.Value is TreeAdd add && add.Id == lastPickedId);
                if (picked != null && list.RowOf(picked) is { } row)
                    return row;

                return SearchField;
            }
        }

        private Control? SearchField => list.FindControl<Control>("PART_Search");

        // The rows are new each time the list shows, so the anchor is marked again then.
        private void MarkAnchor()
        {
            var anchor = hasAnchorRow ? AnchorRow : null;
            foreach (var row in list.RowVisuals)
                MenuAnchor.SetIsAnchor(row, row == anchor);

            if (SearchField is { } search)
                MenuAnchor.SetIsAnchor(search, search == anchor);
        }

        // Opens the panel at a place of PopupAnchoring. The place and the anchor hold while the panel is open.
        // Only UnderCursor has an anchor row: under a button, no row goes on the button. Beside a row, the search field goes on the row.
        public void Open(PopupPlace place, PopupAnchor anchor, IReadOnlyList<TreeAddGroup> groups, AddPanelOptions options)
        {
            if (anchor.Target is not { } target || !Prepare(target, groups, options.Title))
                return;

            card.ShowsTip = false;
            hasAnchorRow = place == PopupPlace.UnderCursor;
            PopupTip.SetShows(flyout, options.ShowsTip);
            anchoring = PopupAnchoring.Use(flyout, place, anchor);
            if (options.ShowsTip)
                anchoring.Placed += card.Place;

            ShowAt(target, options.PassThrough);
        }

        private bool Prepare(Control scope, IReadOnlyList<TreeAddGroup> groups, string? header)
        {
            groups = Available(groups);
            if (groups.Count == 0)
                return false;

            Close();

            PopupTitle.SetText(card, header);
            list.Width = TreeResources.Read<double>(scope, "AddPanelWidth", 200);
            list.KindBrush = kind => BrushOf(scope, kind);
            list.KindIconKey = IconKeyOf;
            list.Groups = groups.Select(ToPicker).ToList();
            return true;
        }

        // True when the panel marks a row to go on the point (see AnchorRow).
        private bool hasAnchorRow = true;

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

            closedByCode = true;
            flyout.Hide();
        }

        private void OnFlyoutClosed(object? sender, EventArgs e)
        {
            var byCode = closedByCode;
            closedByCode = false;
            if (!byCode)
                Dismissed?.Invoke(this, EventArgs.Empty);
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            var add = e.Item.Value as TreeAdd;
            lastPickedId = add?.Id;
            Picked?.Invoke(this, EventArgs.Empty);
            Close();

            // Posted so the popup is gone before the lists change.
            Dispatcher.UIThread.Post(() => add?.Execute?.Invoke());
        }

        private static PickerGroup ToPicker(TreeAddGroup group) =>
            new(group.Header, group.Items.Select(item => new PickerItem(item.Header, item)).ToList(), group.Category);

        private static IReadOnlyList<TreeAddGroup> Available(IReadOnlyList<TreeAddGroup> groups) =>
            groups.Select(group => group with { Items = group.Items.Where(item => item.Enabled).ToList() })
                  .Where(group => group.Items.Count > 0)
                  .ToList();

        // The same palette as the kind squares of a collapsed row, so the two never drift apart.
        private static string? IconKeyOf(object? kind)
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
                brush = tone.Convert(new KindCount(category, 0), typeof(IBrush), nameof(ToneRole.KindSelected), System.Globalization.CultureInfo.InvariantCulture) as IBrush;
                brushes[category] = brush;
            }

            return brush;
        }
    }
}
