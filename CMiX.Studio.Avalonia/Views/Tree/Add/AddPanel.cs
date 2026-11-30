// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Add;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views
{
    // Beside the anchor, the search field lines up with the middle of the anchor, so the pointer moves only a little.
    public sealed class AddPanel
    {
        // Under the anchor, the card starts this far before the anchor.
        private const double BelowOverhang = 8;

        // The value of SpacingSM, when the resource is not found.
        private const double FallbackHeaderToListSpacing = 4;

        // The value of ControlHeightMD, when the resource is not found.
        private const double FallbackRowHeight = 24;

        private readonly Flyout flyout = new() { ShowMode = FlyoutShowMode.Standard };
        private readonly PopupAnchoring anchoring;
        private readonly PopupCard card = new() { Classes = { "rows" } };
        private readonly TextBlock title = new() { VerticalAlignment = VerticalAlignment.Center };
        private readonly StackPanel content = new();
        private readonly ListGroupedSearch list = new() { Collapsible = false };
        private readonly Dictionary<TreeCategory, IBrush?> brushes = new();
        private readonly Converters.CategoryToneConverter tone = new();
        private bool closedByCode;

        public AddPanel()
        {
            content.Children.Add(title);
            content.Children.Add(list);
            card.Content = content;
            flyout.Content = card;

            anchoring = PopupAnchoring.Use(flyout);
            anchoring.Placed += result => card.Place(result);

            flyout.Closed += OnFlyoutClosed;
            list.Picked += OnPicked;
            list.Cancelled += (_, _) => Close();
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
        internal PopupAnchoring Anchoring => anchoring;
        internal ListGroupedSearch List => list;
        internal PopupCard Card => card;
        internal TextBlock Title => title;

        // passThrough keeps the pointer on the menu that opened the panel, in the overlay mode of the popups.
        public void Open(Control anchor, PopupSide side, IReadOnlyList<TreeAddGroup> groups, string? header = null, Rect? anchorRect = null,
                         IInputElement? passThrough = null)
        {
            if (!Prepare(anchor, groups, header))
                return;

            showsTip = false;
            ShowBeside(anchor, side, anchorRect, passThrough);
        }

        public void OpenWithTip(Control anchor, PopupSide side, IReadOnlyList<TreeAddGroup> groups, string? header, Rect? anchorRect)
        {
            if (!Prepare(anchor, groups, header))
                return;

            showsTip = true;
            ShowBeside(anchor, side, anchorRect, null);
        }

        private void ShowBeside(Control anchor, PopupSide side, Rect? anchorRect, IInputElement? passThrough)
        {
            var rowHeight = TreeResources.Read<double>(anchor, "ControlHeightMD", FallbackRowHeight);
            anchoring.Gap = DefaultGap;
            anchoring.Side = side;
            anchoring.Along = null;
            anchoring.Anchor = anchorRect;
            anchoring.AlignOffset = side is PopupSide.Left or PopupSide.Right
                ? SearchCenter(anchor, rowHeight)
                : anchor.Bounds.Width / 2 + BelowOverhang;

            Show(anchor, passThrough);
        }

        // The middle of the search field goes under the point, so the user can type at once.
        public void OpenAtPoint(Control reference, Point point, IReadOnlyList<TreeAddGroup> groups, string? header = null)
        {
            showsTip = false;
            if (!Prepare(reference, groups, header) || TopLevel.GetTopLevel(reference) is not { } top || reference.TranslatePoint(point, top) is not { } inWindow)
                return;

            var rowHeight = TreeResources.Read<double>(reference, "ControlHeightMD", FallbackRowHeight);
            var padding = PaddingOf(reference);

            // A negative gap lifts the card, so the middle of the field is at the point.
            anchoring.Side = PopupSide.Bottom;
            anchoring.Gap = -SearchCenter(reference, rowHeight);
            anchoring.Anchor = new Rect(inWindow, new Size(0, 0));
            anchoring.Along = inWindow.X;
            anchoring.AlignOffset = padding.Left + list.Width / 2;

            Show(reference, null);
        }

        private const double DefaultGap = 8;

        private bool Prepare(Control scope, IReadOnlyList<TreeAddGroup> groups, string? header)
        {
            groups = Available(groups);
            if (groups.Count == 0)
                return false;

            Close();

            var rowHeight = TreeResources.Read<double>(scope, "ControlHeightMD", FallbackRowHeight);
            title.Text = header;
            title.IsVisible = !string.IsNullOrEmpty(header);
            title.Height = rowHeight;
            content.Spacing = HeaderToListSpacing(scope);
            list.Width = TreeResources.Read<double>(scope, "AddPanelWidth", 200);
            list.KindBrush = kind => BrushOf(scope, kind);
            list.KindIconKey = IconKeyOf;
            list.Groups = groups.Select(ToPicker).ToList();
            return true;
        }

        private bool showsTip;

        private void Show(Control anchor, IInputElement? passThrough)
        {
            card.ShowsTip = showsTip;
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

        private static double HeaderToListSpacing(Control scope) =>
            TreeResources.Read(scope, "SpacingSM", FallbackHeaderToListSpacing);

        private static Thickness PaddingOf(Control scope) =>
            TreeResources.Read(scope, "PaddingPopup", new Thickness(4));

        // The outline of the card sits above its padding, so the search field is one line further down.
        private double SearchCenter(Control scope, double rowHeight)
        {
            var padding = PaddingOf(scope);
            var outline = TreeResources.Read(scope, "OutlineThickness", new Thickness(1));
            var header = title.IsVisible ? rowHeight + HeaderToListSpacing(scope) : 0;
            return outline.Top + padding.Top + header + rowHeight / 2;
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            var add = e.Item.Value as TreeAdd;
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
