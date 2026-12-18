// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The menu of an entry of a list of prefabs, with the title of the item and the entries of EntryMenuActions. It acts on the item
    // of the entry, not on the selected item. The data context of the items control of the entry is the manager of the list.
    // The menu is built at each opening, so it shows the state and the shortcuts of that moment.
    public static class ContextMenuPrefab
    {
        // The keys of the menus (see MenuAnchor.GetLastUsed). The menus of a list box take the name of their kind.
        private const string TreeMenuKey = "tree";
        private const string CardMenuKey = "card";

        // Gives an entry of a list the menu of the kind of the list. Rename edits the first name box of the entry.
        public static void AttachTo(Control entry, EntryMenuKind kind) =>
            AttachTo(entry, kind, () => FirstNameBox(entry));

        // Gives an entry of a list the menu of the kind of the list. The name box is the box that Rename edits.
        public static void AttachTo(Control entry, EntryMenuKind kind, Func<TextBoxEditable?> nameBox)
        {
            if (kind == EntryMenuKind.None || ContextMenuOpener.HasMenu(entry))
                return;

            ContextMenuOpener.Attach(entry, () => Build(entry, kind.ToString().ToLowerInvariant(), kind,
                new EntryMenuContext(ListTarget(entry), nameBox(), null), NameOf(entry), null, null));
        }

        // Gives a card of a ListCard the menu of the kind of the list, with the shortcuts of the window.
        // CardMenuKeys gives the header of the card the keys of the menu.
        public static void AttachToCard(Card card, EntryMenuKind kind)
        {
            if (kind == EntryMenuKind.None || ContextMenuOpener.HasMenu(card))
                return;

            ContextMenuOpener.Attach(card, () => Build(card, CardMenuKey, kind, new EntryMenuContext(ListTarget(card), FirstNameBox(card), card),
                NameOf(card), null, command => WindowContext.Of(card)?.Shortcuts[command]));
            CardMenuKeys.WireTo(card, kind);
        }

        // Makes the menu of an entry that is not in a list box, such as an entry of the project tree. The target says which item
        // the menu acts on, and in which list it is. The title is the first line of the menu.
        public static ContextMenu Create(Control entry, EntryMenuKind kind, Func<TargetPlace?> target, Func<string> title,
                                         MenuItemAddPanel? addPanel, Func<string, KeyGesture?>? gestureOf) =>
            Build(entry, TreeMenuKey, kind, new EntryMenuContext(target(), FirstNameBox(entry), null), title, addPanel, gestureOf);

        // Only the menus of the tree and of the cards get the gestures.
        private static ContextMenu Build(Control entry, string menuKey, EntryMenuKind kind, EntryMenuContext context, Func<string> title,
                                         MenuItemAddPanel? addPanel, Func<string, KeyGesture?>? gestureOf)
        {
            var builder = new ContextMenuTitled(entry, menuKey, title, DefaultAnchorOf(addPanel));

            // The Add entry opens the Add panel beside the menu (see PanelAddHover.WireTo). It does not close the menu itself.
            MenuItem? addItem = null;
            if (addPanel is not null)
            {
                addItem = MenuItemIcon.Set(builder.Action(ShortcutCommands.ListAdd, new MenuItem
                {
                    Header = ShortcutCommands.LabelOf(ShortcutCommands.ListAdd),
                    InputGesture = gestureOf?.Invoke(ShortcutCommands.ListAdd),
                    StaysOpenOnClick = true,
                    Classes = { "opens" }
                }), "Add");
                builder.Line();
            }

            foreach (var action in EntryMenuActions.Of(kind, context))
            {
                if (action is null)
                    builder.Line();
                else
                    builder.Add(action with { Gesture = gestureOf?.Invoke(action.Id) });
            }

            var menu = builder.Build();
            if (addPanel is not null && addItem is not null)
                PanelAddHover.WireTo(menu, addItem, addPanel);

            return menu;
        }

        // The menu opens on the entry that was used last, if it has it. Before that it opens on the Add entry of the panel,
        // so a click right after the creation of an item can add what goes in it (a layer in a composition). Else it opens on Duplicate.
        private static string DefaultAnchorOf(MenuItemAddPanel? addPanel)
        {
            if (addPanel is { Primary: true })
                return ShortcutCommands.ListAdd;

            return ShortcutCommands.ListDuplicate;
        }

        private static Func<string> NameOf(Control entry) => () => (entry.DataContext as IPrefab)?.Name.Value?.Trim() ?? string.Empty;

        private static TextBoxEditable? FirstNameBox(Control entry) => entry.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault();

        // The item of an entry of a list, and the manager of the list.
        internal static TargetPlace? ListTarget(Control entry) =>
            TargetPlace.Reached(entry.FindAncestorOfType<ItemsControl>()?.DataContext as PrefabManager, entry.DataContext as IControl);
    }
}
