// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.VisualTree;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Presets;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The entries of the entry menu, and the entries that each kind of list shows. A null entry is a line.
    public static class EntryMenuActions
    {
        public static readonly EntryMenuAction Duplicate = new(ShortcutCommands.ListDuplicate, "Duplicate", context => ListEdit.DuplicateItem(context.Place!));

        // Only a shader card has presets. The entry starts the save in the preset selector of the card.
        public static readonly EntryMenuAction SavePreset = new(ShortcutCommands.ListSavePreset, "Save",
            context => context.Card?.GetVisualDescendants().OfType<SelectorPreset>().FirstOrDefault()?.BeginSave())
        {
            Shows = context => context.Card?.DataContext is TextureShaderBase
        };

        // Rename is greyed when the name box is read only, as on a modifier card.
        public static readonly EntryMenuAction Rename = new(ShortcutCommands.ListRename, "Rename", context =>
        {
            if (context.NameBox != null)
                context.NameBox.IsEditing = true;
        })
        {
            CanRun = context => context.Place != null && context.NameBox is { IsReadOnly: false }
        };

        public static readonly EntryMenuAction MoveUp = new(ShortcutCommands.ListMoveUp, "ArrowUp", context => ListEdit.MoveItemUp(context.Place!))
        {
            CanRun = context => context.Place != null && ListEdit.CanMoveItemUp(context.Place)
        };

        public static readonly EntryMenuAction MoveDown = new(ShortcutCommands.ListMoveDown, "ArrowDown", context => ListEdit.MoveItemDown(context.Place!))
        {
            CanRun = context => context.Place != null && ListEdit.CanMoveItemDown(context.Place)
        };

        public static readonly EntryMenuAction MoveToTop = new(ShortcutCommands.ListMoveToTop, "MoveToTop", context => ListEdit.MoveItemToTop(context.Place!))
        {
            CanRun = context => context.Place != null && ListEdit.CanMoveItemUp(context.Place)
        };

        public static readonly EntryMenuAction MoveToBottom = new(ShortcutCommands.ListMoveToBottom, "MoveToBottom", context => ListEdit.MoveItemToBottom(context.Place!))
        {
            CanRun = context => context.Place != null && ListEdit.CanMoveItemDown(context.Place)
        };

        public static readonly EntryMenuAction Remove = new(ShortcutCommands.ListRemove, "Remove", context => ListEdit.RemoveItem(context.Place!))
        {
            ReplacesData = true
        };

        public static readonly EntryMenuAction Delete = Remove with { Label = "Delete" };

        public static readonly EntryMenuAction DeleteEverywhere = new(ShortcutCommands.ListRemoveEverywhere, "Remove",
            context => context.Place!.List.RemoveEverywhere(context.Place.Item))
        {
            ReplacesData = true
        };

        // A group has no item, so its target is null and every entry is greyed. Save Preset shows only with a shader card.
        public static IReadOnlyList<EntryMenuAction?> Of(EntryMenuKind kind) => kind switch
        {
            EntryMenuKind.Slot or EntryMenuKind.Group => [Duplicate, SavePreset, Rename, null, MoveUp, MoveDown, MoveToTop, MoveToBottom, null, Remove],
            EntryMenuKind.Composable => [Duplicate, SavePreset, Rename, null, MoveUp, MoveDown, MoveToTop, MoveToBottom, null, Delete],
            EntryMenuKind.Repository => [Duplicate, Rename, null, DeleteEverywhere],
            _ => [],
        };
    }
}
