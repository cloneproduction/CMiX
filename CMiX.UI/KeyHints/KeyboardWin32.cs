// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Input;

namespace CMiX.UI.KeyHints;

// The keyboard language that the user picked in Windows, user32: the key at a place of the keyboard, and the sign on a key.
public static class KeyboardWin32
{
    private const uint ScanCodeToVirtualKey = 1;
    private const uint VirtualKeyToSign = 2;

    // Windows sets this bit for a dead key, as ^ on a French keyboard.
    private const uint DeadKey = 0x80000000;

    // The keys whose sign changes with the language, with the number that Windows gives them.
    private static readonly IReadOnlyDictionary<uint, Key> SignKeys = new Dictionary<uint, Key>
    {
        [0xBA] = Key.Oem1,
        [0xBB] = Key.OemPlus,
        [0xBC] = Key.OemComma,
        [0xBD] = Key.OemMinus,
        [0xBE] = Key.OemPeriod,
        [0xBF] = Key.Oem2,
        [0xC0] = Key.Oem3,
        [0xDB] = Key.Oem4,
        [0xDC] = Key.Oem5,
        [0xDD] = Key.Oem6,
        [0xDE] = Key.Oem7,
        [0xDF] = Key.Oem8,
        [0xE2] = Key.Oem102,
    };

    [DllImport("user32.dll")]
    private static extern nint GetKeyboardLayout(uint thread);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyExW")]
    private static extern uint MapVirtualKeyEx(uint code, uint mapType, nint layout);

    // The number of the keyboard language of this thread. It changes when the user picks another one.
    public static nint CurrentLayout() => GetKeyboardLayout(0);

    // The scan code is the place of a key. The Z of a German keyboard is at the place of the Y of a US keyboard.
    public static Key KeyAt(uint scanCode)
    {
        var virtualKey = MapVirtualKeyEx(scanCode, ScanCodeToVirtualKey, CurrentLayout());
        return virtualKey switch
        {
            >= 'A' and <= 'Z' => Key.A + (int)(virtualKey - 'A'),
            >= '0' and <= '9' => Key.D0 + (int)(virtualKey - '0'),
            _ => SignKeys.GetValueOrDefault(virtualKey, Key.None),
        };
    }

    // The sign that the key writes with no modifier. Null for a letter, a digit and a key with a name.
    public static string? SignOf(Key key)
    {
        var virtualKey = SignKeys.FirstOrDefault(entry => entry.Value == key).Key;
        if (virtualKey == 0)
            return null;

        var sign = MapVirtualKeyEx(virtualKey, VirtualKeyToSign, CurrentLayout()) & ~DeadKey;
        return sign == 0 ? null : ((char)sign).ToString();
    }
}
