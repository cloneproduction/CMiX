// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input.Platform;
using Avalonia.Styling;
using CMiX.UI.Menus;

namespace CMiX.UI.Values
{
    // Builds the menu of a value editor: the title, Reset, Reset All when the owner has it, Copy and Paste for an IValueText, and the presets of an IValuePresets.
    internal static class ValueMenu
    {
        // The ids of the entries (see MenuAnchor.Id). The labels can change without touching them.
        private const string CopyId = "value.copy";
        private const string PasteId = "value.paste";
        private const string ResetId = "value.reset";
        private const string ResetAllId = "value.reset-all";
        private const string PresetId = "value.preset.";
        private const string MenuKey = "value";

        public static ContextMenu Create(Control owner)
        {
            var builder = StartWithReset(owner);
            AddCopyAndPaste(owner, builder);
            return Finish(owner, builder);
        }

        public static ContextMenu CreateWithResetAll(Control owner)
        {
            var builder = StartWithReset(owner);
            var resetAllItem = builder.Action(ResetAllId, new MenuItem { Header = "Reset All" });
            MenuAnchor.SetReplacesData(resetAllItem, true);
            resetAllItem.Bind(MenuItem.CommandProperty, new Binding("ResetAllCommand") { Source = owner });
            AddCopyAndPaste(owner, builder);
            return Finish(owner, builder);
        }

        // The entries of Create, then a line and one entry for each preset of an IValuePresets. A preset replaces the value.
        public static ContextMenu CreateWithPresets(Control owner)
        {
            var builder = StartWithReset(owner);
            AddCopyAndPaste(owner, builder);
            AddPresets(owner, builder);
            return Finish(owner, builder);
        }

        private static void AddPresets(Control owner, ContextMenuTitled builder)
        {
            if (owner is not IValuePresets presets)
                return;

            var names = presets.PresetNames();
            if (names.Count == 0)
                return;

            builder.Line();
            for (var i = 0; i < names.Count; i++)
            {
                var index = i;
                var presetItem = builder.Action(PresetId + index, new MenuItem { Header = names[i] });
                MenuAnchor.SetReplacesData(presetItem, true);
                presetItem.Click += (_, _) => presets.LoadPreset(index);
            }
        }

        // The title and Reset. Copy stays the entry under the pointer on the first open, so a quick click resets nothing.
        private static ContextMenuTitled StartWithReset(Control owner)
        {
            var builder = new ContextMenuTitled(owner, MenuKey, () => ControlTitle.Of(owner), CopyId);
            var resetItem = builder.Action(ResetId, new MenuItem { Header = "Reset" });
            resetItem.Bind(MenuItem.CommandProperty, new Binding("ResetCommand") { Source = owner });
            return builder;
        }

        // A line, then Copy and Paste, for an IValueText.
        private static void AddCopyAndPaste(Control owner, ContextMenuTitled builder)
        {
            if (owner is not IValueText valueText)
                return;

            builder.Line();
            var copyItem = builder.Action(CopyId, new MenuItem { Header = "Copy" });
            copyItem.Click += async (_, _) => await CopyAsync(owner, valueText);
            var pasteItem = builder.Action(PasteId, new MenuItem { Header = "Paste", IsEnabled = false });
            pasteItem.Click += async (_, _) => await PasteAsync(owner, valueText);
        }

        private static ContextMenu Finish(Control owner, ContextMenuTitled builder)
        {
            var menu = builder.Build();
            var copyItem = EntryOf(menu, CopyId);
            var pasteItem = EntryOf(menu, PasteId);
            var resetItem = EntryOf(menu, ResetId)!;

            // The clipboard can change after the menu is built, so it is read each time the menu opens.
            menu.Opening += async (_, _) =>
            {
                if (resetItem.Icon == null)
                    SetIcons(copyItem, pasteItem, resetItem);

                if (copyItem != null && pasteItem != null && owner is IValueText target)
                {
                    copyItem.IsEnabled = target.CanCopyValueText();
                    pasteItem.IsEnabled = target.CanPasteValueText(await ReadClipboardAsync(owner));
                }
            };

            return menu;
        }

        private static MenuItem? EntryOf(ContextMenu menu, string id) =>
            menu.Items.OfType<MenuItem>().FirstOrDefault(item => MenuAnchor.GetId(item) == id);

        // The icons are made the first time the menu opens, because most menus never open.
        private static void SetIcons(MenuItem? copyItem, MenuItem? pasteItem, MenuItem resetItem)
        {
            if (copyItem != null)
                MenuItemIcon.Set(copyItem, "Copy");
            if (pasteItem != null)
                MenuItemIcon.Set(pasteItem, "Paste");
            MenuItemIcon.Set(resetItem, "Reset");
        }

        // A clipboard set on a top level takes the place of the clipboard of the system for the menus in it.
        public static readonly AttachedProperty<IValueClipboard?> ClipboardProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, IValueClipboard?>("Clipboard", typeof(ValueMenu));

        public static void SetClipboard(TopLevel topLevel, IValueClipboard? clipboard) => topLevel.SetValue(ClipboardProperty, clipboard);

        private static IValueClipboard? ClipboardOf(Control owner)
        {
            var topLevel = TopLevel.GetTopLevel(owner);
            if (topLevel?.GetValue(ClipboardProperty) is { } clipboard)
                return clipboard;
            return topLevel?.Clipboard is { } system ? new SystemClipboard(system) : null;
        }

        private sealed class SystemClipboard(IClipboard clipboard) : IValueClipboard
        {
            public Task<string?> GetTextAsync() => clipboard.GetTextAsync();

            public Task SetTextAsync(string text) => clipboard.SetTextAsync(text);
        }

        public static async Task CopyAsync(Control owner, IValueText valueText)
        {
            var clipboard = ClipboardOf(owner);
            if (clipboard != null)
                await clipboard.SetTextAsync(valueText.CopyValueText());
        }

        public static async Task PasteAsync(Control owner, IValueText valueText)
        {
            var text = await ReadClipboardAsync(owner);
            if (valueText.CanPasteValueText(text))
                valueText.PasteValueText(text);
        }

        private static async Task<string?> ReadClipboardAsync(Control owner)
        {
            var clipboard = ClipboardOf(owner);
            return clipboard == null ? null : await clipboard.GetTextAsync();
        }

        // Keeps the default menu of the owner in step with its reset commands, once the owner is in the visual tree.
        // Call it once in the constructor of the owner.
        public static void Follow(Control owner, AvaloniaProperty resetCommand) =>
            FollowCommands(owner, resetCommand, null, null);

        // The same for an owner that also has a reset all command.
        public static void FollowWithResetAll(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty resetAllCommand) =>
            FollowCommands(owner, resetCommand, resetAllCommand, null);

        // The same for an IValuePresets. A change of the presets property builds the menu again.
        public static void FollowWithPresets(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty presets) =>
            FollowCommands(owner, resetCommand, null, presets);

        private static void FollowCommands(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty? resetAllCommand, AvaloniaProperty? presets)
        {
            ContextMenu? ownMenu = null;
            var attached = false;

            void Refresh() => Update(
                owner,
                owner.GetValue(resetCommand) as ICommand,
                resetAllCommand == null ? null : owner.GetValue(resetAllCommand) as ICommand,
                ref ownMenu);

            owner.AttachedToVisualTree += (_, _) =>
            {
                attached = true;
                Refresh();
            };
            owner.PropertyChanged += (_, e) =>
            {
                if (!attached)
                    return;

                if (e.Property == presets)
                {
                    RemoveOwnMenu(owner, ref ownMenu);
                    Refresh();
                    return;
                }

                if (e.Property == resetCommand || e.Property == resetAllCommand)
                    Refresh();
            };
        }

        private static void RemoveOwnMenu(Control owner, ref ContextMenu? ownMenu)
        {
            if (ownMenu != null && owner.ContextMenu == ownMenu)
                owner.ContextMenu = null;
            ownMenu = null;
        }

        // The owner has the default menu only while it has a reset command. A menu set in XAML stays.
        private static void Update(Control owner, ICommand? resetCommand, ICommand? resetAllCommand, ref ContextMenu? ownMenu)
        {
            if (resetCommand == null)
            {
                RemoveOwnMenu(owner, ref ownMenu);
                return;
            }

            var withResetAll = resetAllCommand != null;
            if (ownMenu != null && owner.ContextMenu == ownMenu && HasResetAll(ownMenu) != withResetAll)
                owner.ContextMenu = null;

            if (owner.ContextMenu != null)
                return;

            if (withResetAll)
                ownMenu = CreateWithResetAll(owner);
            else if (owner is IValuePresets)
                ownMenu = CreateWithPresets(owner);
            else
                ownMenu = Create(owner);
            owner.ContextMenu = ownMenu;
        }

        private static bool HasResetAll(ContextMenu menu) => EntryOf(menu, ResetAllId) != null;
    }
}
