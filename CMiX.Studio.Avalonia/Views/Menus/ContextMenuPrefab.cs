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
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Views.Tree.Input.Focus;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Input;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The menu of an entry of a list of prefabs, in the look of ContextMenuTitled. It starts with the name of the item and acts on the item
    // of the entry, not on the selected item. The data context of the items control of the entry is the manager of the list.
    // The caller picks the entries and the lines between them.
    public sealed class ContextMenuPrefab
    {
        // The ids of the entries (see MenuAnchor.Id). The labels can change without touching them.
        private const string AddId = "entry.add";
        private const string DuplicateId = "entry.duplicate";
        private const string SavePresetId = "entry.save-preset";
        private const string RenameId = "entry.rename";
        private const string MoveUpId = "entry.move-up";
        private const string MoveDownId = "entry.move-down";
        private const string MoveToTopId = "entry.move-to-top";
        private const string MoveToBottomId = "entry.move-to-bottom";
        private const string RemoveId = "entry.remove";
        private const string RemoveEverywhereId = "entry.remove-everywhere";

        // The keys of the menus (see MenuAnchor.GetLastUsed). The menus of a list box take the name of their kind.
        private const string TreeMenuKey = "tree";
        private const string CardMenuKey = "card";

        private readonly Func<TextBoxEditable?> _nameBox;
        private readonly Func<TargetPlace?> _target;
        private readonly IReadOnlyList<MenuItemAdd> _adds;
        private readonly MenuItemAddPanel? _addPanel;
        private readonly Func<string, KeyGesture?>? _gestureOf;
        private readonly ContextMenuTitled _builder;
        private readonly List<MenuItem> _towardsTheStart = new();
        private readonly List<MenuItem> _towardsTheEnd = new();
        private readonly List<MenuItem> _inertEntries = new();
        private readonly List<(MenuItem Entry, string Command)> _shortcutEntries = new();
        private readonly Dictionary<MenuItem, Action> _runs = new();
        private bool _inert;
        private MenuItem? _addItem;
        private MenuItem? _renameEntry;
        private MenuItem? _savePresetEntry;
        private Card? _card;
        private ContextMenu? _menu;
        private PanelAddHover? _hover;

        private ContextMenuPrefab(Control entry, string menuKey, Func<TextBoxEditable?> nameBox, Func<TargetPlace?> target,
                              IReadOnlyList<MenuItemAdd> adds, Func<string>? title, MenuItemAddPanel? addPanel = null, Func<string, KeyGesture?>? gestureOf = null)
        {
            _nameBox = nameBox;
            _target = target;
            _adds = adds;
            _addPanel = addPanel;
            _gestureOf = gestureOf;
            // The menu opens on the entry that was used last, if it has it. Before that it opens on the first entry that adds, so a click
            // right after the creation of an item can add what goes in it (a layer in a composition). Entries without such an add open on Duplicate.
            // The Add entry of the panel counts as such an add.
            _builder = new ContextMenuTitled(entry, menuKey, title ?? (() => (entry.DataContext as IPrefab)?.Name.Value?.Trim() ?? string.Empty),
                                             addPanel is { Primary: true } ? AddId : adds.FirstOrDefault()?.Id ?? DuplicateId);
        }

        // Gives an entry of a list the menu of the kind of the list. Rename edits the first name box of the entry.
        public static void AttachTo(Control entry, EntryMenuKind kind) =>
            AttachTo(entry, kind, () => entry.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault());

        // Gives an entry of a list the menu of the kind of the list. The menu is built once the entry is in the window,
        // because the theme of the menu comes from the resources of the app.
        // The name box is the box that Rename edits.
        public static void AttachTo(Control entry, EntryMenuKind kind, Func<TextBoxEditable?> nameBox)
        {
            if (kind == EntryMenuKind.None || entry.ContextMenu != null) return;

            var menuKey = kind.ToString().ToLowerInvariant();
            if (entry.IsAttachedToVisualTree())
                entry.ContextMenu = new ContextMenuPrefab(entry, menuKey, nameBox, () => ListTarget(entry), Array.Empty<MenuItemAdd>(), null).BuildFor(kind);
            else
                entry.AttachedToVisualTree += (_, _) => entry.ContextMenu ??= new ContextMenuPrefab(entry, menuKey, nameBox, () => ListTarget(entry), Array.Empty<MenuItemAdd>(), null).BuildFor(kind);
        }

        // Gives a card of a ListCard the menu of the kind of the list, with the shortcuts of the window.
        // A key on the header of the card runs the entry of the menu with that gesture. List.Add presses the add button of the list.
        public static void AttachToCard(Card card, EntryMenuKind kind)
        {
            if (kind == EntryMenuKind.None || card.ContextMenu != null) return;

            var builder = new ContextMenuPrefab(card, CardMenuKey, () => card.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault(), () => ListTarget(card),
                                            Array.Empty<MenuItemAdd>(), null, gestureOf: command => ShortcutsOf(card)?[command]);
            builder._card = card;
            if (card.IsAttachedToVisualTree())
                card.ContextMenu = builder.BuildFor(kind);
            else
                card.AttachedToVisualTree += (_, _) => card.ContextMenu ??= builder.BuildFor(kind);

            card.KeyDown += (_, e) => builder.RunEntryOfKey(card, e);
        }

        // The shortcut map of the main window.
        private static ShortcutMap? ShortcutsOf(Control entry) => WindowContext.Of(entry)?.Shortcuts;

        // Only a key on the header runs an entry. A key in a text box, or while a mode of the card or of its list runs, does nothing.
        private void RunEntryOfKey(Card card, KeyEventArgs e)
        {
            if (e.Handled || _menu == null || !card.IsInHeader(e.Source) || TreeFocus.IsInTextBox(e.Source) || IsInMode(card))
                return;

            if (_gestureOf?.Invoke(ShortcutCommands.ListAdd)?.Matches(e) == true && card.FindAncestorOfType<ListCard>() is { } list)
            {
                list.PressAddButton();
                e.Handled = true;
                return;
            }

            foreach (var (entry, command) in _shortcutEntries)
            {
                if (_gestureOf?.Invoke(command)?.Matches(e) != true)
                    continue;

                RefreshEntries();
                if (entry.IsEnabled && _runs.TryGetValue(entry, out var run))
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

        // Makes the menu of an entry that is not in a list box, such as an entry of the project tree. The target says which item
        // the menu acts on, and in which list it is. The adds are the entries at the top. The title is the first line of the menu.
        public static ContextMenu Create(Control entry, EntryMenuKind kind, Func<TargetPlace?> target,
                                         IReadOnlyList<MenuItemAdd> adds, Func<string> title, Func<TextBoxEditable?>? nameBox = null,
                                         MenuItemAddPanel? addPanel = null, Func<string, KeyGesture?>? gestureOf = null)
        {
            nameBox ??= () => entry.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault();
            var builder = new ContextMenuPrefab(entry, TreeMenuKey, nameBox, target, adds, title, addPanel, gestureOf);
            var menu = builder.BuildFor(kind);

            // The caller opens the menu in code, which does not raise Opening, and builds a new menu for each opening.
            builder.RefreshEntries();
            return menu;
        }

        private ContextMenu BuildFor(EntryMenuKind kind)
        {
            if (_addPanel != null)
                AddPanelEntry();

            foreach (var add in _adds)
                Add(add);

            if (_adds.Count > 0 || _addPanel != null)
                Line();

            // A group has no item of its own, so it shows the entries of an item greyed, and they do nothing.
            _inert = kind == EntryMenuKind.Group;
            if (_inert)
                kind = EntryMenuKind.Slot;

            Duplicate();
            // Only a shader card has presets. The menu is built once the card has its item.
            if (_card is { DataContext: TextureShaderBase } && kind is EntryMenuKind.Slot or EntryMenuKind.Composable)
                SavePreset(_card);
            Rename();
            Line();
            switch (kind)
            {
                case EntryMenuKind.Slot:
                    Moves();
                    Line();
                    Remove("Remove");
                    break;
                case EntryMenuKind.Composable:
                    Moves();
                    Line();
                    Remove("Delete");
                    break;
                case EntryMenuKind.Repository:
                    RemoveEverywhere("Delete Everywhere");
                    break;
            }
            return Build();
        }

        // An entry that adds one thing. Posted so the popup closes before the bound list changes.
        private void Add(MenuItemAdd add) =>
            Iconed(_builder.Action(add.Id, add.Header, () => Dispatcher.UIThread.Post(() => add.Execute?.Invoke())), "Add");

        // The Add entry opens the Add panel beside the menu. The pointer resting on the entry, a click, Enter and the Right key open it.
        // The menu stays open while the panel is open. The entry does not close the menu itself.
        private void AddPanelEntry()
        {
            _addItem = Iconed(_builder.Action(AddId, new MenuItem { Header = "Add", StaysOpenOnClick = true }), "Add");
            _addItem.Classes.Add("opens");
            ShowShortcut(_addItem, ShortcutCommands.ListAdd);
            _hover = new PanelAddHover(_addPanel!.Panel, _addItem, PopupSubmenu.OpenDelay, OpenAddPanel);
            _addItem.Click += (_, _) => OpenAddPanel();
            _addItem.PointerEntered += (_, _) => _hover?.Schedule();
            _addItem.PointerExited += (_, _) =>
            {
                if (_addPanel?.Panel.IsOpen != true)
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

        // Opens the panel beside the menu, with its search field on the Add entry.
        private void OpenAddPanel()
        {
            _hover?.Stop();
            if (_addPanel == null || _hover == null || _menu is not { IsOpen: true } || _addPanel.Panel.IsOpen)
                return;

            var groups = _addPanel.Groups();
            if (groups.Count == 0)
                return;

            _hover.Open(groups);
        }

        // The shortcut of a command, on the right of its entry. Only a menu that is given the gestures shows them (the menus of the tree and of the cards).
        private MenuItem ShowShortcut(MenuItem entry, string command)
        {
            _shortcutEntries.Add((entry, command));
            if (_gestureOf?.Invoke(command) is { } gesture)
                entry.InputGesture = gesture;

            return entry;
        }

        // A card keeps its menu, so the menu shows the gestures of the map at each opening.
        private void RefreshShortcuts()
        {
            if (_gestureOf == null)
                return;

            foreach (var (entry, command) in _shortcutEntries)
                entry.InputGesture = _gestureOf(command);
        }
        private void Duplicate() => ShowShortcut(Entry(DuplicateId, "Duplicate", "Duplicate", ListEdit.DuplicateItem), ShortcutCommands.ListDuplicate);

        // The entry shows only on the card of a shader. It starts the save in the preset selector of the card.
        private void SavePreset(Card card) => _savePresetEntry = Entry(SavePresetId, "Save preset", "Save", _ =>
            card.GetVisualDescendants().OfType<SelectorPreset>().FirstOrDefault()?.BeginSave());

        private void Rename() => _renameEntry = ShowShortcut(Entry(RenameId, "Rename", "Rename", _ =>
        {
            if (_nameBox() is { } nameBox)
                nameBox.IsEditing = true;
        }), ShortcutCommands.ListRename);

        private void Moves()
        {
            _towardsTheStart.Add(ShowShortcut(Entry(MoveUpId, "Move Up", "ArrowUp", ListEdit.MoveItemUp), ShortcutCommands.ListMoveUp));
            _towardsTheEnd.Add(ShowShortcut(Entry(MoveDownId, "Move Down", "ArrowDown", ListEdit.MoveItemDown), ShortcutCommands.ListMoveDown));
            _towardsTheStart.Add(Entry(MoveToTopId, "Move To Top", "MoveToTop", ListEdit.MoveItemToTop));
            _towardsTheEnd.Add(Entry(MoveToBottomId, "Move To Bottom", "MoveToBottom", ListEdit.MoveItemToBottom));
        }

        private void Remove(string header) =>
            MenuAnchor.SetReplacesData(ShowShortcut(Entry(RemoveId, header, "Remove", ListEdit.RemoveItem), ShortcutCommands.ListRemove), true);

        private void RemoveEverywhere(string header) =>
            MenuAnchor.SetReplacesData(Entry(RemoveEverywhereId, header, "Remove", place => place.List.RemoveEverywhere(place.Item)), true);

        private void Line() => _builder.Line();

        private ContextMenu Build()
        {
            var menu = _builder.Build();
            foreach (var entry in _inertEntries)
                entry.IsEnabled = false;

            _menu = menu;
            menu.Opening += (_, _) => RefreshEntries();
            if (_addPanel != null)
                WireAddPanel(menu);

            return menu;
        }

        // The panel is a child of the menu in PopupClose: a pick in the panel closes the menu too, and the pointer on the panel is near
        // the menu. The pointer on another entry closes only the panel. The menu looks after the panel only while it is open, because
        // one panel serves many menus.
        private void WireAddPanel(ContextMenu menu)
        {
            foreach (var item in menu.ItemsSource?.OfType<MenuItem>() ?? Enumerable.Empty<MenuItem>())
            {
                if (!ReferenceEquals(item, _addItem))
                    item.PointerEntered += (_, _) => _hover?.Close();
            }

            // The Add entry can open under the pointer (see MenuAnchor), and then no enter comes.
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

        private MenuItem Entry(string id, string header, string icon, Action<TargetPlace> action)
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
            var entry = Iconed(_builder.Action(id, header, run), icon);
            _runs[entry] = run;
            return entry;
        }

        // The icon of an entry, at the size of the icons of the menus.
        private MenuItem Iconed(MenuItem entry, string icon)
        {
            if (_inert)
                _inertEntries.Add(entry);

            return MenuItemIcon.Set(entry, icon);
        }

        // The item of an entry of a list, and the manager of the list.
        private static TargetPlace? ListTarget(Control entry) =>
            TargetPlace.Reached(entry.FindAncestorOfType<ItemsControl>()?.DataContext as PrefabManager, entry.DataContext as IControl);

        private TargetPlace? Target() => _target();

        private void RefreshEntries()
        {
            RefreshMoveEntries();
            RefreshRenameEntry();
            RefreshSavePresetEntry();
            RefreshShortcuts();
        }

        private void RefreshSavePresetEntry()
        {
            if (_savePresetEntry != null)
                _savePresetEntry.IsVisible = _card?.DataContext is TextureShaderBase;
        }

        // The Rename entry is disabled when the name box of the entry is read only, as on a modifier card.
        private void RefreshRenameEntry()
        {
            if (_renameEntry != null && !_inert)
                _renameEntry.IsEnabled = _nameBox() is { IsReadOnly: false };
        }

        // A move entry that cannot move the item is disabled.
        private void RefreshMoveEntries()
        {
            var place = Target();
            foreach (var entry in _towardsTheStart)
                entry.IsEnabled = place != null && ListEdit.CanMoveItemUp(place);
            foreach (var entry in _towardsTheEnd)
                entry.IsEnabled = place != null && ListEdit.CanMoveItemDown(place);
        }
    }
}
