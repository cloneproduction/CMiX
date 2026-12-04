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
    // The menu of a value editor. The owner must have a ResetCommand property.
    // The menu starts with the title of the owner (see ControlTitle) and a line (see ContextMenuTitled).
    // An owner that is an IValueText also gets the rows Copy and Paste. They use the clipboard of the system (see ClipboardProperty).
    // An owner with a ResetAllCommand also gets a Reset All row while that command is set.
    // The menu opens with the row that the user used last under the pointer. The first time, it is Copy. Reset All is never under the pointer.
    // The binding has an explicit Source because a menu popup cannot reach back to its owner through TemplatedParent.
    internal static class ValueMenu
    {
        // The ids of the rows (see MenuAnchor.Id). The labels can change without touching them.
        private const string CopyId = "value.copy";
        private const string PasteId = "value.paste";
        private const string ResetId = "value.reset";
        private const string ResetAllId = "value.reset-all";
        private const string MenuKey = "value";

        public static ContextMenu Create(Control owner)
        {
            var builder = StartWithValueRows(owner);
            return Finish(owner, builder);
        }

        public static ContextMenu CreateWithResetAll(Control owner)
        {
            var builder = StartWithValueRows(owner);
            var resetAllItem = builder.Action(ResetAllId, new MenuItem { Header = "Reset All" });
            MenuAnchor.SetReplacesData(resetAllItem, true);
            resetAllItem.Bind(MenuItem.CommandProperty, new Binding("ResetAllCommand") { Source = owner });
            return Finish(owner, builder);
        }

        // The title, Copy and Paste for an IValueText, and Reset.
        private static ContextMenuTitled StartWithValueRows(Control owner)
        {
            var builder = new ContextMenuTitled(owner, MenuKey, () => ControlTitle.Of(owner), CopyId);

            if (owner is IValueText valueText)
            {
                var copyItem = builder.Action(CopyId, new MenuItem { Header = "Copy" });
                copyItem.Click += async (_, _) => await CopyAsync(owner, valueText);
                var pasteItem = builder.Action(PasteId, new MenuItem { Header = "Paste", IsEnabled = false });
                pasteItem.Click += async (_, _) => await PasteAsync(owner, valueText);
                builder.Line();
            }

            var resetItem = builder.Action(ResetId, new MenuItem { Header = "Reset" });
            resetItem.Bind(MenuItem.CommandProperty, new Binding("ResetCommand") { Source = owner });
            return builder;
        }

        private static ContextMenu Finish(Control owner, ContextMenuTitled builder)
        {
            var menu = builder.Build();
            var copyItem = RowOf(menu, CopyId);
            var pasteItem = RowOf(menu, PasteId);
            var resetItem = RowOf(menu, ResetId)!;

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

        private static MenuItem? RowOf(ContextMenu menu, string id) =>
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

        private static async Task CopyAsync(Control owner, IValueText valueText)
        {
            var clipboard = ClipboardOf(owner);
            if (clipboard != null)
                await clipboard.SetTextAsync(valueText.CopyValueText());
        }

        private static async Task PasteAsync(Control owner, IValueText valueText)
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
            FollowCommands(owner, resetCommand, null);

        // The same for an owner that also has a reset all command.
        public static void FollowWithResetAll(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty resetAllCommand) =>
            FollowCommands(owner, resetCommand, resetAllCommand);

        private static void FollowCommands(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty? resetAllCommand)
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
                if (attached && (e.Property == resetCommand || e.Property == resetAllCommand))
                    Refresh();
            };
        }

        // The owner has the default menu only while it has a reset command. A menu set in XAML stays.
        private static void Update(Control owner, ICommand? resetCommand, ICommand? resetAllCommand, ref ContextMenu? ownMenu)
        {
            if (resetCommand == null)
            {
                if (ownMenu != null && owner.ContextMenu == ownMenu)
                    owner.ContextMenu = null;
                ownMenu = null;
                return;
            }

            var withResetAll = resetAllCommand != null;
            if (ownMenu != null && owner.ContextMenu == ownMenu && HasResetAll(ownMenu) != withResetAll)
                owner.ContextMenu = null;

            if (owner.ContextMenu != null)
                return;

            if (withResetAll)
                ownMenu = CreateWithResetAll(owner);
            else
                ownMenu = Create(owner);
            owner.ContextMenu = ownMenu;
        }

        private static bool HasResetAll(ContextMenu menu) => RowOf(menu, ResetAllId) != null;
    }
}
