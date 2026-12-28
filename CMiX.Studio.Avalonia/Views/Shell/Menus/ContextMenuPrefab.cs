// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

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
            new EntryMenuContext(ListTarget(entry), nameBox(), null), NameOf(entry), null));
    }

    // Gives a card of a ListCard the menu of the kind of the list, with the shortcuts of the window.
    // CardMenuKeys gives the header of the card the keys of the menu.
    public static void AttachToCard(Card card, EntryMenuKind kind)
    {
        if (kind == EntryMenuKind.None || ContextMenuOpener.HasMenu(card))
            return;

        ContextMenuOpener.Attach(card, () => Build(card, CardMenuKey, kind, new EntryMenuContext(ListTarget(card), FirstNameBox(card), card),
            NameOf(card), command => WindowContext.Of(card)?.Shortcuts[command]));
        CardMenuKeys.WireTo(card, kind);
    }

    // Makes the menu of an entry that is not in a list box, such as an entry of the project tree. The target says which item
    // the menu acts on, and in which list it is. The title is the first line of the menu. A groupItems command adds the entry Group.
    // A duplicateItem command replaces the action of the entry Duplicate.
    public static ContextMenu Create(Control entry, EntryMenuKind kind, Func<TargetPlace?> target, Func<string> title,
                                     Func<string, KeyGesture?>? gestureOf, ICommand? groupItems, ICommand? duplicateItem) =>
        Build(entry, TreeMenuKey, kind,
            new EntryMenuContext(target(), FirstNameBox(entry), null) { GroupItems = groupItems, DuplicateItem = duplicateItem }, title, gestureOf);

    // Only the menus of the tree and of the cards get the gestures.
    private static ContextMenu Build(Control entry, string menuKey, EntryMenuKind kind, EntryMenuContext context, Func<string> title,
                                     Func<string, KeyGesture?>? gestureOf)
    {
        var builder = new ContextMenuTitled(entry, menuKey, title, ShortcutCommands.ListDuplicate);

        foreach (var action in EntryMenuActions.Of(kind, context))
        {
            if (action is null)
                builder.Line();
            else
                builder.Add(action with { Gesture = gestureOf?.Invoke(action.Id) });
        }

        return builder.Build();
    }

    private static Func<string> NameOf(Control entry) => () => ItemNames.Of(entry.DataContext as IControl).Trim();

    private static TextBoxEditable? FirstNameBox(Control entry) => entry.GetVisualDescendants().OfType<TextBoxEditable>().FirstOrDefault();

    // The item of an entry of a list, and the manager of the list.
    internal static TargetPlace? ListTarget(Control entry) =>
        TargetPlace.Reached(entry.FindAncestorOfType<ItemsControl>()?.DataContext as PrefabManager, entry.DataContext as IControl);
}
