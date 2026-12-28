// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The keyboard language of the user: which key is at each place, and the text on it.
public interface IKeyboardLanguage
{
    // Another number after the user picked another language.
    nint Id { get; }

    // The scan code is the place of a key. None when the language has no key there.
    Key KeyAt(uint scanCode);

    string TextOf(Key key);
}
