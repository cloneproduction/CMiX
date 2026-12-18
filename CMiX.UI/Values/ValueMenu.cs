// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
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

        // Copy is the entry under the pointer on the first open, so a quick click resets nothing.
        private static ContextMenu Build(Control owner, ICommand resetCommand, ICommand? resetAllCommand)
        {
            var builder = new ContextMenuTitled(owner, MenuKey, () => ControlTitle.Of(owner), CopyId);
            builder.Add(new MenuAction(ResetId, "Reset", "Reset", () => resetCommand.Execute(null)) { CanRun = resetCommand.CanExecute(null) });
            if (resetAllCommand != null)
            {
                builder.Add(new MenuAction(ResetAllId, "Reset All", null, () => resetAllCommand.Execute(null))
                {
                    CanRun = resetAllCommand.CanExecute(null),
                    ReplacesData = true,
                });
            }

            AddCopyAndPaste(owner, builder);
            if (resetAllCommand == null)
                AddPresets(owner, builder);
            return builder.Build();
        }

        // A line and one entry for each preset of an IValuePresets. A preset replaces the value.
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
                builder.Add(new MenuAction(PresetId + index, names[i], null, () => presets.LoadPreset(index)) { ReplacesData = true });
            }
        }

        // A line, then Copy and Paste, for an IValueText. Paste is greyed until the clipboard is read.
        private static void AddCopyAndPaste(Control owner, ContextMenuTitled builder)
        {
            if (owner is not IValueText valueText)
                return;

            builder.Line();
            builder.Add(new MenuAction(CopyId, "Copy", "Copy", async () => await CopyAsync(owner, valueText)) { CanRun = valueText.CanCopyValueText() });
            var pasteItem = builder.Add(new MenuAction(PasteId, "Paste", "Paste", async () => await PasteAsync(owner, valueText)));
            pasteItem.IsEnabled = false;
            _ = EnablePasteAsync(owner, valueText, pasteItem);
        }

        private static async Task EnablePasteAsync(Control owner, IValueText valueText, MenuItem pasteItem)
        {
            pasteItem.IsEnabled = valueText.CanPasteValueText(await ReadClipboardAsync(owner));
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

        // The owner has the menu while it has a reset command, once the owner is in the visual tree.
        // Call it once in the constructor of the owner.
        public static void Follow(Control owner, AvaloniaProperty resetCommand) =>
            FollowCommands(owner, resetCommand, null);

        // The same for an owner that also has a reset all command.
        public static void FollowWithResetAll(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty resetAllCommand) =>
            FollowCommands(owner, resetCommand, resetAllCommand);

        // The same for an IValuePresets. The menu reads the presets when it opens.
        public static void FollowWithPresets(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty presets) =>
            FollowCommands(owner, resetCommand, null);

        private static void FollowCommands(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty? resetAllCommand)
        {
            var attached = false;

            ContextMenu? Build()
            {
                if (owner.GetValue(resetCommand) is not ICommand reset)
                    return null;

                ICommand? resetAll = null;
                if (resetAllCommand != null)
                    resetAll = owner.GetValue(resetAllCommand) as ICommand;
                return ValueMenu.Build(owner, reset, resetAll);
            }

            void Refresh()
            {
                if (owner.GetValue(resetCommand) is ICommand)
                    ContextMenuOpener.Attach(owner, Build);
                else
                    ContextMenuOpener.Detach(owner);
            }

            owner.AttachedToVisualTree += (_, _) =>
            {
                attached = true;
                Refresh();
            };
            owner.PropertyChanged += (_, e) =>
            {
                if (attached && e.Property == resetCommand)
                    Refresh();
            };
        }
    }
}
