// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One key of the drawn keyboard with the shortcut that it shows. ShortcutKeyboard writes it.
public sealed class ShortcutKey : ObservableObject
{
    private string? label;
    private bool isHere;
    private bool isFree;
    private bool hasMore;
    private bool isPressed;
    private bool isConflict;
    private string? tip;

    internal ShortcutKey(KeyboardKey key)
    {
        Key = key;
    }

    public KeyboardKey Key { get; }

    public bool IsModifier => Key.Modifier != KeyModifiers.None;

    // The English short name of the shown shortcut. Null when the key shows none.
    public string? Label
    {
        get => label;
        internal set => SetProperty(ref label, value);
    }

    // True when the key does something with the shown modifiers.
    public bool IsHere
    {
        get => isHere;
        internal set => SetProperty(ref isHere, value);
    }

    // True when the key has no shortcut with any modifier.
    public bool IsFree
    {
        get => isFree;
        internal set => SetProperty(ref isFree, value);
    }

    // True when the key has a shortcut with other modifiers than the shown ones.
    public bool HasMore
    {
        get => hasMore;
        internal set => SetProperty(ref hasMore, value);
    }

    // True for a key that the user holds, a modifier that is on, and the keys of the line under the pointer.
    public bool IsPressed
    {
        get => isPressed;
        internal set => SetProperty(ref isPressed, value);
    }

    public bool IsConflict
    {
        get => isConflict;
        internal set => SetProperty(ref isConflict, value);
    }

    // One line for each shortcut of the key, in the language of the application. Null for a free key.
    public string? Tip
    {
        get => tip;
        internal set => SetProperty(ref tip, value);
    }
}
