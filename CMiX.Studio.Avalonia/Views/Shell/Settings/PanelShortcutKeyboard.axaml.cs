// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

// The drawn keyboard of the Keymap page: each key with its shortcut. Its data context is a ShortcutKeyboard.
public partial class PanelShortcutKeyboard : UserControl
{
    public PanelShortcutKeyboard()
    {
        InitializeComponent();
    }

    private void OnKeyPointerEntered(object? sender, PointerEventArgs e)
    {
        if (DataContext is ShortcutKeyboard keyboard)
            keyboard.PointedKey = KeyOf(sender);
    }

    // The pointer can enter the next key before it leaves this one.
    private void OnKeyPointerExited(object? sender, PointerEventArgs e)
    {
        if (DataContext is ShortcutKeyboard keyboard && keyboard.PointedKey == KeyOf(sender))
            keyboard.PointedKey = null;
    }

    private static Key? KeyOf(object? button) => ((button as Control)?.DataContext as ShortcutKey)?.Key.Key;
}
