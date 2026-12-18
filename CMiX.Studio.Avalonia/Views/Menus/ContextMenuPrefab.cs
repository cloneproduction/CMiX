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
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Tree.Input.Focus;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The menu of an entry of a list of prefabs, with the title of the item and the entries of EntryMenuActions. It acts on the item
    // of the entry, not on the selected item. The data context of the items control of the entry is the manager of the list.
    public sealed class ContextMenuPrefab
    {
        // The keys of the menus (see MenuAnchor.GetLastUsed). The menus of a list box take the name of their kind.
        private const string TreeMenuKey = "tree";
        private const string CardMenuKey = "card";

        private sealed record BuiltEntry(MenuItem Item, EntryMenuAction Action, RelayCommand Command);

        private readonly Func<TextBoxEditable?> _nameBox;
        private readonly Func<TargetPlace?> _target;
        private readonly MenuItemAddPanel? _addPanel;
        private readonly Func<string, KeyGesture?>? _gestureOf;
        private readonly ContextMenuTitled _builder;
        private readonly List<BuiltEntry> _built = new();
        private MenuItem? _addItem;
        private Card? _card;
        private ContextMenu? _menu;

        private ContextMenuPrefab(Control entry, string menuKey, Func<TextBoxEditable?> nameBox, Func<TargetPlace?> target,
                              Func<string>? title, MenuItemAddPanel? addPanel, Func<string, KeyGesture?>? gestureOf)
        {
            _nameBox = nameBox;
            _target = target;
            _addPanel = addPanel;
            _gestureOf = gestureOf;
            // The menu opens on the entry that was used last, if it has it. Before that it opens on the Add entry of the panel,
            // so a click right after the creation of an item can add what goes in it (a layer in a composition). Else it opens on Duplicate.
            _builder = new ContextMenuTitled(entry, menuKey, title ?? (() => (entry.DataContext as IPrefab)?.Name.Value?.Trim() ?? string.Empty),
                                             addPanel is { Primary: true } ? ShortcutCommands.ListAdd : ShortcutCommands.ListDuplicate);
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

            ContextMenu Build() => new ContextMenuPrefab(entry, kind.ToString().ToLowerInvariant(), nameBox, () => ListTarget(entry), null, null, null).BuildFor(kind);
            if (entry.IsAttachedToVisualTree())
                entry.ContextMenu = Build();
            else
                entry.AttachedToVisualTree += (_, _) => entry.ContextMenu ??= Build();
        }

        // Gives a card of a ListCard the menu of the kind of the list, with the shortcuts of the window.
        // A key on the header of the card runs the entry of the menu with that gesture. List.Add presses the add button of the list.
        public static void AttachToCard(Card card, EntryMenuKind kind)
        {
            if (kind == EntryMenuKind.None || card.ContextMenu != null) return;

            var builder = new ContextMenuPrefab(card, CardMenuKey, () => card.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault(), () => ListTarget(card),
                                            null, null, command => WindowContext.Of(card)?.Shortcuts[command]);
            builder._card = card;
            if (card.IsAttachedToVisualTree())
                card.ContextMenu = builder.BuildFor(kind);
            else
                card.AttachedToVisualTree += (_, _) => card.ContextMenu ??= builder.BuildFor(kind);

            card.KeyDown += (_, e) => builder.RunEntryOfKey(card, e);
        }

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

            var built = _built.FirstOrDefault(entry => _gestureOf?.Invoke(entry.Action.Command)?.Matches(e) == true);
            if (built == null || !built.Command.CanExecute(null))
                return;

            built.Command.Execute(null);
            e.Handled = true;
        }

        private static bool IsInMode(Card card) =>
            card.FindAncestorOfType<ListCard>() is { IsDragging: true }
            || card.GetVisualDescendants().OfType<IModeTemporary>().Any(mode => mode.IsInMode);

        // Makes the menu of an entry that is not in a list box, such as an entry of the project tree. The target says which item
        // the menu acts on, and in which list it is. The title is the first line of the menu.
        public static ContextMenu Create(Control entry, EntryMenuKind kind, Func<TargetPlace?> target, Func<string> title,
                                         MenuItemAddPanel? addPanel, Func<string, KeyGesture?>? gestureOf)
        {
            var builder = new ContextMenuPrefab(entry, TreeMenuKey, () => entry.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault(),
                                                target, title, addPanel, gestureOf);
            var menu = builder.BuildFor(kind);

            // The caller opens the menu in code, which does not raise Opening, and builds a new menu for each opening.
            builder.RefreshEntries();
            return menu;
        }

        private ContextMenu BuildFor(EntryMenuKind kind)
        {
            // The Add entry opens the Add panel beside the menu (see PanelAddHover.WireTo). It does not close the menu itself.
            if (_addPanel != null)
            {
                _addItem = MenuItemIcon.Set(_builder.Action(ShortcutCommands.ListAdd,
                    new MenuItem { Header = ShortcutCommands.LabelOf(ShortcutCommands.ListAdd), StaysOpenOnClick = true, Classes = { "opens" } }), "Add");
                _builder.Line();
            }

            // An entry that does not show when the menu is built is not built, as Save Preset on a card that is not a shader.
            var context = Context();
            foreach (var action in EntryMenuActions.Of(kind))
            {
                if (action == null)
                    _builder.Line();
                else if (action.Shows(context))
                    AddEntry(action);
            }

            _menu = _builder.Build();
            _menu.Opening += (_, _) => RefreshEntries();
            if (_addPanel != null && _addItem != null)
                PanelAddHover.WireTo(_menu, _addItem, _addPanel);

            return _menu;
        }

        // The click reads the context once and posts the run, so the popup closes first. An entry can be recycled before the post runs.
        private void AddEntry(EntryMenuAction action)
        {
            var command = new RelayCommand(() =>
            {
                var context = Context();
                if (context.Place == null) return;
                Dispatcher.UIThread.Post(() => action.Run(context));
            }, () => action.CanRun(Context()));

            var item = MenuItemIcon.Set(_builder.Action(action.Command, new MenuItem { Header = action.Label, Command = command }), action.Icon);
            if (action.ReplacesData)
                MenuAnchor.SetReplacesData(item, true);

            _built.Add(new BuiltEntry(item, action, command));
        }

        private EntryMenuContext Context() => new(_target(), _nameBox(), _card);

        // The item of an entry of a list, and the manager of the list.
        private static TargetPlace? ListTarget(Control entry) =>
            TargetPlace.Reached(entry.FindAncestorOfType<ItemsControl>()?.DataContext as PrefabManager, entry.DataContext as IControl);

        // Only the menus of the tree and of the cards get the gestures. A card keeps its menu, so each opening reads the map again.
        private void RefreshEntries()
        {
            var context = Context();
            foreach (var built in _built)
            {
                built.Command.NotifyCanExecuteChanged();
                built.Item.IsVisible = built.Action.Shows(context);
                built.Item.InputGesture = _gestureOf?.Invoke(built.Action.Command);
            }

            if (_addItem != null && _gestureOf != null)
                _addItem.InputGesture = _gestureOf(ShortcutCommands.ListAdd);
        }
    }
}
