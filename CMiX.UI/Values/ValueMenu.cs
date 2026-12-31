// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Language;
using CMiX.UI.Menus;

namespace CMiX.UI.Values;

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

    // The context of the name of a preset in the table of words.
    public const string PresetContext = "ValuePreset|";

    private static ContextMenu BuildWithoutReset(Control owner)
    {
        var builder = new ContextMenuTitled(owner, MenuKey, () => ControlTitle.Of(owner));
        AddCopyAndPaste(owner, builder);
        return builder.Build();
    }

    private static ContextMenu Build(Control owner, ICommand resetCommand, ICommand? resetAllCommand)
    {
        var builder = new ContextMenuTitled(owner, MenuKey, () => ControlTitle.Of(owner));
        builder.Add(new MenuAction(ResetId, UiText.Of("Reset"), "Reset", () => resetCommand.Execute(null)) { CanRun = resetCommand.CanExecute(null) });
        if (resetAllCommand is not null)
        {
            builder.Add(new MenuAction(ResetAllId, UiText.Of("Reset All"), null, () => resetAllCommand.Execute(null))
            {
                CanRun = resetAllCommand.CanExecute(null),
                ReplacesData = true,
            });
        }

        if (owner is IValueText)
            builder.Line();
        AddCopyAndPaste(owner, builder);
        if (resetAllCommand is null)
            AddPresets(owner, builder);
        return builder.Build();
    }

    // A line and one entry for each preset of an IValuePresets. A preset replaces the value. All the presets come with CMiX, so their names are translated.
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
            builder.Add(new MenuAction(PresetId + index, UiText.Of(PresetContext + names[i]), null, () => presets.LoadPreset(index)) { ReplacesData = true });
        }
    }

    // Copy and Paste, for an IValueText. Paste is greyed until the clipboard is read.
    private static void AddCopyAndPaste(Control owner, ContextMenuTitled builder)
    {
        if (owner is not IValueText valueText)
            return;

        builder.Add(new MenuAction(CopyId, UiText.Of("Copy"), "Copy", async () => await CopyAsync(owner, valueText)) { CanRun = valueText.CanCopyValueText() });
        var pasteItem = builder.Add(new MenuAction(PasteId, UiText.Of("Paste"), "Paste", async () => await PasteAsync(owner, valueText)));
        pasteItem.IsEnabled = false;
        _ = EnablePasteAsync(owner, valueText, pasteItem);
    }

    private static async Task EnablePasteAsync(Control owner, IValueText valueText, MenuItem pasteItem)
    {
        pasteItem.IsEnabled = valueText.CanPasteValueText(await ClipboardText.ReadSilentlyAsync(owner));
    }

    public static Task CopyAsync(Control owner, IValueText valueText) =>
        ClipboardText.WriteAsync(owner, valueText.CopyValueText());

    public static async Task PasteAsync(Control owner, IValueText valueText)
    {
        var text = await ClipboardText.ReadAsync(owner);
        if (valueText.CanPasteValueText(text))
            valueText.PasteValueText(text);
    }

    // The owner has the menu while it has a reset command, once the owner is in the visual tree.
    // The menu reads the presets of an IValuePresets when it opens. Call it once in the constructor of the owner.
    public static void Follow(Control owner, AvaloniaProperty resetCommand) =>
        FollowCommands(owner, resetCommand, null);

    // The owner always has the menu. With no reset command the menu has only Copy and Paste.
    public static void FollowWithOptionalReset(Control owner, AvaloniaProperty resetCommand) =>
        ContextMenuOpener.Attach(owner, () =>
        {
            if (owner.GetValue(resetCommand) is ICommand reset)
                return Build(owner, reset, null);
            return BuildWithoutReset(owner);
        });

    // The same as Follow, for an owner that also has a reset all command.
    public static void FollowWithResetAll(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty resetAllCommand) =>
        FollowCommands(owner, resetCommand, resetAllCommand);

    private static void FollowCommands(Control owner, AvaloniaProperty resetCommand, AvaloniaProperty? resetAllCommand)
    {
        var attached = false;

        ContextMenu? Build()
        {
            if (owner.GetValue(resetCommand) is not ICommand reset)
                return null;

            ICommand? resetAll = null;
            if (resetAllCommand is not null)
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
