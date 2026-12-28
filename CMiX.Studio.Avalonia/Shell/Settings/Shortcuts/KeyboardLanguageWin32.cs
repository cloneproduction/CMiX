// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The keyboard language that the user picked in Windows.
public sealed class KeyboardLanguageWin32 : IKeyboardLanguage
{
    public nint Id => KeyboardWin32.CurrentLayout();

    public Key KeyAt(uint scanCode) => KeyboardWin32.KeyAt(scanCode);

    public string TextOf(Key key) => key == Key.None ? string.Empty : KeyGestureToTextConverter.TextOf(key);
}
