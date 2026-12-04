// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CMiX.UI.Popups;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The menu of a row of a list of prefabs, in the look of the other menus (see ContextMenuTitled). It starts
    // with the name of the item and acts on the item of the row, not on the selected item.
    // The items control that holds the row has the manager of the list as its data context.
    // The caller picks the rows and the lines between them.
    public sealed class PrefabRowMenu
    {
        // The ids of the rows (see MenuAnchor.Id). The labels can change without touching them.
        private const string AddId = "row.add";
        private const string DuplicateId = "row.duplicate";
        private const string RenameId = "row.rename";
        private const string MoveUpId = "row.move-up";
        private const string MoveDownId = "row.move-down";
        private const string MoveToTopId = "row.move-to-top";
        private const string MoveToBottomId = "row.move-to-bottom";
        private const string RemoveId = "row.remove";
        private const string RemoveEverywhereId = "row.remove-everywhere";

        // The keys of the menus (see MenuAnchor.GetLastUsed). The menus of a list box take the name of their kind.
        private const string TreeMenuKey = "tree";
        private const string CardMenuKey = "card";

        private readonly Func<TextBoxEditable?> _nameBox;
        private readonly Func<TargetPlace?> _target;
        private readonly IReadOnlyList<RowMenuAdd> _adds;
        private readonly AddMenuRow? _addRow;
        private readonly Func<string, KeyGesture?>? _gestureOf;
        private readonly ContextMenuTitled _builder;
        private readonly List<MenuItem> _towardsTheStart = new();
        private readonly List<MenuItem> _towardsTheEnd = new();
        private readonly List<MenuItem> _inertRows = new();
        private readonly List<(MenuItem Row, string Command)> _shortcutRows = new();
        private readonly Dictionary<MenuItem, Action> _runs = new();
        private bool _inert;
        private MenuItem? _addItem;
        private MenuItem? _renameRow;
        private ContextMenu? _menu;
        private PanelAddHover? _hover;

        private PrefabRowMenu(Control row, string menuKey, Func<TextBoxEditable?> nameBox, Func<TargetPlace?> target,
                              IReadOnlyList<RowMenuAdd> adds, Func<string>? title, AddMenuRow? addRow = null, Func<string, KeyGesture?>? gestureOf = null)
        {
            _nameBox = nameBox;
            _target = target;
            _adds = adds;
            _addRow = addRow;
            _gestureOf = gestureOf;
            // The menu opens on the row that was used last, if it has it. Before that it opens on the first row that adds, so a click
            // right after the creation of an item can add what goes in it (a layer in a composition). Rows without such an add open on Duplicate.
            // The Add row of the panel counts as such an add.
            _builder = new ContextMenuTitled(row, menuKey, title ?? (() => (row.DataContext as IPrefab)?.PrefabService.Name.Value?.Trim() ?? string.Empty),
                                             addRow is { Primary: true } ? AddId : adds.FirstOrDefault()?.Id ?? DuplicateId);
        }

        // Gives a row of a list the menu of the kind of the list. Rename edits the first name box of the row.
        public static void AttachTo(Control row, RowMenuKind kind) =>
            AttachTo(row, kind, () => row.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault());

        // Gives a row of a list the menu of the kind of the list. The menu is built once the row is in the window,
        // because the theme of the menu comes from the resources of the app.
        // The name box is the box that Rename edits.
        public static void AttachTo(Control row, RowMenuKind kind, Func<TextBoxEditable?> nameBox)
        {
            if (kind == RowMenuKind.None || row.ContextMenu != null) return;

            var menuKey = kind.ToString().ToLowerInvariant();
            if (row.IsAttachedToVisualTree())
                row.ContextMenu = new PrefabRowMenu(row, menuKey, nameBox, () => ListTarget(row), Array.Empty<RowMenuAdd>(), null).BuildFor(kind);
            else
                row.AttachedToVisualTree += (_, _) => row.ContextMenu ??= new PrefabRowMenu(row, menuKey, nameBox, () => ListTarget(row), Array.Empty<RowMenuAdd>(), null).BuildFor(kind);
        }

        // Gives a card of a ListCard the menu of the kind of the list, with the shortcuts of the window.
        // A key on the header of the card runs the row of the menu with that gesture. List.Add presses the add button of the list.
        public static void AttachToCard(Card card, RowMenuKind kind)
        {
            if (kind == RowMenuKind.None || card.ContextMenu != null) return;

            var builder = new PrefabRowMenu(card, CardMenuKey, () => card.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault(), () => ListTarget(card),
                                            Array.Empty<RowMenuAdd>(), null, gestureOf: command => ShortcutsOf(card)?[command]);
            if (card.IsAttachedToVisualTree())
                card.ContextMenu = builder.BuildFor(kind);
            else
                card.AttachedToVisualTree += (_, _) => card.ContextMenu ??= builder.BuildFor(kind);

            card.KeyDown += (_, e) => builder.RunRowOfKey(card, e);
        }

        // The shortcut map of the main window.
        private static ShortcutMap? ShortcutsOf(Control row) => StudioServices.Of(row)?.Shortcuts;

        // Only a key on the header runs a row. A key in a text box, or while a mode of the card or of its list runs, does nothing.
        private void RunRowOfKey(Card card, KeyEventArgs e)
        {
            if (e.Handled || _menu == null || !card.IsInHeader(e.Source) || TreeFocus.IsInTextBox(e.Source) || IsInMode(card))
                return;

            if (_gestureOf?.Invoke("List.Add")?.Matches(e) == true && card.FindAncestorOfType<ListCard>() is { } list)
            {
                list.PressAddButton();
                e.Handled = true;
                return;
            }

            foreach (var (row, command) in _shortcutRows)
            {
                if (_gestureOf?.Invoke(command)?.Matches(e) != true)
                    continue;

                RefreshRows();
                if (row.IsEnabled && _runs.TryGetValue(row, out var run))
                {
                    run();
                    e.Handled = true;
                }
                return;
            }
        }

        private static bool IsInMode(Card card) =>
            card.FindAncestorOfType<ListCard>() is { IsDragging: true }
            || card.GetVisualDescendants().OfType<IModeTemporary>().Any(mode => mode.IsInMode);

        // Makes the menu of a row that is not in a list box, such as a row of the project tree. The target says which item
        // the menu acts on, and in which list it is. The adds are the rows at the top. The title is the first line of the menu.
        public static ContextMenu Create(Control row, RowMenuKind kind, Func<TargetPlace?> target,
                                         IReadOnlyList<RowMenuAdd> adds, Func<string> title, Func<TextBoxEditable?>? nameBox = null,
                                         AddMenuRow? addRow = null, Func<string, KeyGesture?>? gestureOf = null)
        {
            nameBox ??= () => row.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault();
            var builder = new PrefabRowMenu(row, TreeMenuKey, nameBox, target, adds, title, addRow, gestureOf);
            var menu = builder.BuildFor(kind);

            // The caller opens the menu in code, which does not raise Opening, and builds a new menu for each opening.
            builder.RefreshRows();
            return menu;
        }

        private ContextMenu BuildFor(RowMenuKind kind)
        {
            if (_addRow != null)
                AddPanelRow();

            foreach (var add in _adds)
                Add(add);

            if (_adds.Count > 0 || _addRow != null)
                Line();

            // A group has no item of its own, so it shows the rows of an item greyed, and they do nothing.
            _inert = kind == RowMenuKind.Group;
            if (_inert)
                kind = RowMenuKind.Slot;

            Duplicate();
            Rename();
            Line();
            switch (kind)
            {
                case RowMenuKind.Slot:
                    Moves();
                    Line();
                    Remove("Remove");
                    break;
                case RowMenuKind.Composable:
                    Moves();
                    Line();
                    Remove("Delete");
                    break;
                case RowMenuKind.Repository:
                    RemoveEverywhere("Delete Everywhere");
                    break;
            }
            return Build();
        }

        // A row that adds one thing. Posted so the popup closes before the bound list changes.
        private void Add(RowMenuAdd add) =>
            Iconed(_builder.Action(add.Id, add.Header, () => Dispatcher.UIThread.Post(() => add.Execute?.Invoke())), "Add");

        // The time the pointer rests on the Add row before the panel opens beside the menu.
        private static readonly TimeSpan PanelDelay = TimeSpan.FromMilliseconds(250);

        // The Add row opens the Add panel beside the menu. The pointer resting on the row, a click, Enter and the Right key open it.
        // The menu stays open while the panel is open. The row does not close the menu itself.
        private void AddPanelRow()
        {
            _addItem = Iconed(_builder.Action(AddId, new MenuItem { Header = "Add", StaysOpenOnClick = true }), "Add");
            _addItem.Classes.Add("opens");
            ShowShortcut(_addItem, "List.Add");
            _hover = new PanelAddHover(_addRow!.Panel, _addItem, PanelDelay, OpenAddPanel);
            _addItem.Click += (_, _) => OpenAddPanel();
            _addItem.PointerEntered += (_, _) => _hover?.Schedule();
            _addItem.PointerExited += (_, _) =>
            {
                if (_addRow?.Panel.IsOpen != true)
                    _hover?.Stop();
            };
            _addItem.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Right)
                {
                    OpenAddPanel();
                    e.Handled = true;
                }
            };
        }

        // Opens the panel beside the menu, with its search field on the Add row.
        private void OpenAddPanel()
        {
            _hover?.Stop();
            if (_addRow == null || _hover == null || _menu is not { IsOpen: true } || _addRow.Panel.IsOpen)
                return;

            var groups = _addRow.Groups();
            if (groups.Count == 0)
                return;

            _hover.Open(groups);
        }

        // The shortcut of a command, on the right of its row. Only a menu that is given the gestures shows them (the menus of the tree and of the cards).
        private MenuItem ShowShortcut(MenuItem row, string command)
        {
            _shortcutRows.Add((row, command));
            if (_gestureOf?.Invoke(command) is { } gesture)
                row.InputGesture = gesture;

            return row;
        }

        // A card keeps its menu, so the menu shows the gestures of the map at each opening.
        private void RefreshShortcuts()
        {
            if (_gestureOf == null)
                return;

            foreach (var (row, command) in _shortcutRows)
                row.InputGesture = _gestureOf(command);
        }
        private void Duplicate() => ShowShortcut(Row(DuplicateId, "Duplicate", "Duplicate", ListEdit.DuplicateItem), "List.Duplicate");

        private void Rename() => _renameRow = ShowShortcut(Row(RenameId, "Rename", "Rename", _ =>
        {
            if (_nameBox() is { } nameBox)
                nameBox.IsEditing = true;
        }), "List.Rename");

        private void Moves()
        {
            _towardsTheStart.Add(ShowShortcut(Row(MoveUpId, "Move Up", "ArrowUp", ListEdit.MoveItemUp), "List.MoveUp"));
            _towardsTheEnd.Add(ShowShortcut(Row(MoveDownId, "Move Down", "ArrowDown", ListEdit.MoveItemDown), "List.MoveDown"));
            _towardsTheStart.Add(Row(MoveToTopId, "Move To Top", "MoveToTop", ListEdit.MoveItemToTop));
            _towardsTheEnd.Add(Row(MoveToBottomId, "Move To Bottom", "MoveToBottom", ListEdit.MoveItemToBottom));
        }

        private void Remove(string header) =>
            MenuAnchor.SetReplacesData(ShowShortcut(Row(RemoveId, header, "Remove", ListEdit.RemoveItem), "List.Remove"), true);

        private void RemoveEverywhere(string header) =>
            MenuAnchor.SetReplacesData(Row(RemoveEverywhereId, header, "Remove", place => place.List.RemoveEverywhere(place.Item)), true);

        private void Line() => _builder.Line();

        private ContextMenu Build()
        {
            var menu = _builder.Build();
            foreach (var row in _inertRows)
                row.IsEnabled = false;

            _menu = menu;
            menu.Opening += (_, _) => RefreshRows();
            if (_addRow != null)
                WireAddPanel(menu);

            return menu;
        }

        // The panel is a child of the menu in PopupClose: a pick in the panel closes the menu too, and the pointer on the panel is near
        // the menu. The pointer on another row closes only the panel. The menu looks after the panel only while it is open, because
        // one panel serves many menus.
        private void WireAddPanel(ContextMenu menu)
        {
            foreach (var item in menu.ItemsSource?.OfType<MenuItem>() ?? Enumerable.Empty<MenuItem>())
            {
                if (!ReferenceEquals(item, _addItem))
                    item.PointerEntered += (_, _) => _hover?.Close();
            }

            // The Add row can open under the pointer (see MenuAnchor), and then no enter comes.
            menu.Opened += (_, _) =>
            {
                if (_addItem != null && MenuAnchor.GetIsAnchor(_addItem))
                    _hover?.Schedule();
            };
            menu.Closed += (_, _) =>
            {
                _hover?.Close();
                _hover?.Dispose();
            };
        }

        private MenuItem Row(string id, string header, string icon, Action<TargetPlace> action)
        {
            Action run = () =>
            {
                if (Target() is not { } target) return;
                // Posted so the popup closes before the bound list changes. The place of the item is read again then.
                Dispatcher.UIThread.Post(() =>
                {
                    if (TargetPlace.Reached(target.List, target.Item) is { } place)
                        action(place);
                });
            };
            var row = Iconed(_builder.Action(id, header, run), icon);
            _runs[row] = run;
            return row;
        }

        // The icon of a row, at the size of the icons of the menus.
        private MenuItem Iconed(MenuItem row, string icon)
        {
            if (_inert)
                _inertRows.Add(row);

            return MenuItemIcon.Set(row, icon);
        }

        // The item of a row of a list, and the manager of the list.
        private static TargetPlace? ListTarget(Control row) =>
            TargetPlace.Reached(row.FindAncestorOfType<ItemsControl>()?.DataContext as PrefabManager, row.DataContext as IControl);

        private TargetPlace? Target() => _target();

        private void RefreshRows()
        {
            RefreshMoveRows();
            RefreshRenameRow();
            RefreshShortcuts();
        }

        // The Rename row is disabled when the name box of the row is read only, as on a modifier card.
        private void RefreshRenameRow()
        {
            if (_renameRow != null && !_inert)
                _renameRow.IsEnabled = _nameBox() is { IsReadOnly: false };
        }

        // A move row that cannot move the item is disabled.
        private void RefreshMoveRows()
        {
            var place = Target();
            foreach (var row in _towardsTheStart)
                row.IsEnabled = place != null && ListEdit.CanMoveItemUp(place);
            foreach (var row in _towardsTheEnd)
                row.IsEnabled = place != null && ListEdit.CanMoveItemDown(place);
        }
    }
}
