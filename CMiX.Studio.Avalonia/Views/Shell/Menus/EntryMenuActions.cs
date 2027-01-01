// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia.VisualTree;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Language;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// The entries of the entry menu, and the entries that each kind of list shows. A null entry is a line.
// The id of an entry is its command name: the key of its shortcut.
public static class EntryMenuActions
{
    // The empty space of the tree has no item, so its place is null and every entry is greyed. Save shows only with a shader card.
    public static IReadOnlyList<MenuAction?> Of(EntryMenuKind kind, EntryMenuContext context)
    {
        if (kind == EntryMenuKind.Repository)
            return [Duplicate(context), Rename(context), null, RemoveEverywhere(context)];

        if (kind is not (EntryMenuKind.Slot or EntryMenuKind.Group or EntryMenuKind.Composable))
            return [];

        var actions = new List<MenuAction?> { Duplicate(context) };
        if (context.GroupItems is { } groupItems)
            actions.Add(Group(groupItems));

        if (context.Card?.DataContext is TextureShaderBase)
            actions.Add(SavePreset(context));

        actions.AddRange([Rename(context), null, MoveUp(context), MoveDown(context), MoveToTop(context), MoveToBottom(context), null]);
        if (kind == EntryMenuKind.Composable)
            actions.Add(Remove(context) with { Label = UiText.Of("Delete") });
        else
            actions.Add(Remove(context));

        return actions;
    }

    private static MenuAction Duplicate(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListDuplicate, "Duplicate", DuplicateOf(context)) with { CanRun = context.Place is not null };

    // The menu of the tree runs the command of the tree, which also shows the copy in the inspector.
    private static Action DuplicateOf(EntryMenuContext context)
    {
        if (context.DuplicateItem is { } duplicateItem)
            return () => duplicateItem.Execute(null);

        return () => context.Place!.List.Edits.DuplicateItem(context.Place.Item);
    }

    // The entry is greyed when the selected rows cannot go into a group.
    private static MenuAction Group(ICommand groupItems) =>
        Entry(ShortcutCommands.TreeGroup, TreeIcons.CompositionKey, () => groupItems.Execute(null)) with { CanRun = groupItems.CanExecute(null) };

    // The entry starts the save in the preset selector of the card.
    private static MenuAction SavePreset(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListSavePreset, "Save", () => context.Card?.GetVisualDescendants().OfType<SelectorPreset>().FirstOrDefault()?.BeginSave())
            with { CanRun = context.Place is not null };

    // Rename is greyed when the name box is read only, as on a modifier card.
    private static MenuAction Rename(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListRename, "Rename", () =>
        {
            if (context.NameBox is not null)
                context.NameBox.IsEditing = true;
        }) with { CanRun = context.Place is not null && context.NameBox is { IsReadOnly: false } };

    private static MenuAction MoveUp(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListMoveUp, "ArrowUp", () => context.Place!.List.Edits.MoveItemUp(context.Place.Item))
            with { CanRun = context.Place is not null && context.Place.List.CanMoveItemUp(context.Place.Item) };

    private static MenuAction MoveDown(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListMoveDown, "ArrowDown", () => context.Place!.List.Edits.MoveItemDown(context.Place.Item))
            with { CanRun = context.Place is not null && context.Place.List.CanMoveItemDown(context.Place.Item) };

    private static MenuAction MoveToTop(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListMoveToTop, "MoveToTop", () => context.Place!.List.Edits.MoveItemToTop(context.Place.Item))
            with { CanRun = context.Place is not null && context.Place.List.CanMoveItemUp(context.Place.Item) };

    private static MenuAction MoveToBottom(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListMoveToBottom, "MoveToBottom", () => context.Place!.List.Edits.MoveItemToBottom(context.Place.Item))
            with { CanRun = context.Place is not null && context.Place.List.CanMoveItemDown(context.Place.Item) };

    private static MenuAction Remove(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListRemove, "Remove", () => context.Place!.List.Edits.RemoveItem(context.Place.Item))
            with { CanRun = context.Place is not null, ReplacesData = true };

    private static MenuAction RemoveEverywhere(EntryMenuContext context) =>
        Entry(ShortcutCommands.ListRemoveEverywhere, "Remove", () => context.Place!.List.Edits.RemoveEverywhere(context.Place.Item))
            with { CanRun = context.Place is not null, ReplacesData = true };

    // The label is the label of the command in Preferences.
    private static MenuAction Entry(string command, string icon, Action run) => new(command, UiText.Of(ShortcutCommands.LabelOf(command)), icon, run);
}
