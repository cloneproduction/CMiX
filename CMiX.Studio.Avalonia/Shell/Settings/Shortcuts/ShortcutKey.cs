// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One key of the drawn keyboard with the shortcut that it shows. ShortcutKeyboard writes it.
public sealed class ShortcutKey : ObservableObject
{
    private string? label;
    private IReadOnlyList<ShortcutMark> marks = [];
    private bool isHere;
    private bool isEverywhere;
    private bool isPicked;
    private bool isConflict;
    private bool isHeld;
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

    // The shortcuts that need more modifiers than the shown ones.
    public IReadOnlyList<ShortcutMark> Marks
    {
        get => marks;
        internal set
        {
            if (!marks.SequenceEqual(value))
                SetProperty(ref marks, value);
        }
    }

    // True when the shown shortcut is one of the place.
    public bool IsHere
    {
        get => isHere;
        internal set => SetProperty(ref isHere, value);
    }

    // True when the shown shortcut is one of a global scope.
    public bool IsEverywhere
    {
        get => isEverywhere;
        internal set => SetProperty(ref isEverywhere, value);
    }

    public bool IsPicked
    {
        get => isPicked;
        internal set => SetProperty(ref isPicked, value);
    }

    public bool IsConflict
    {
        get => isConflict;
        internal set => SetProperty(ref isConflict, value);
    }

    // True for a modifier key that is held, locked or a part of the pointed shortcut.
    public bool IsHeld
    {
        get => isHeld;
        internal set => SetProperty(ref isHeld, value);
    }

    // One line for each shortcut of the key, in the language of the application. Null for a free key.
    public string? Tip
    {
        get => tip;
        internal set => SetProperty(ref tip, value);
    }
}
