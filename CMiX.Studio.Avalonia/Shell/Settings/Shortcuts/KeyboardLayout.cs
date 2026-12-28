// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The keys of a US keyboard with no number pad, and the place of each one.
public static class KeyboardLayout
{
    // The left side of the block of the arrows. The main block ends at 15.
    private const double ArrowsX = 15.25;

    public static IReadOnlyList<KeyboardKey> Keys { get; } =
    [
        .. Place(0, 0, [Cap(Key.Escape, "Esc")]),
        .. Place(2, 0, FunctionKeys(1)),
        .. Place(6.5, 0, FunctionKeys(5)),
        .. Place(11, 0, FunctionKeys(9)),

        .. Place(0, 1, [Cap(Key.OemTilde, "`"), .. Digits("1234567890"), Cap(Key.OemMinus, "-"), Cap(Key.OemPlus, "="),
            Wide(Key.Back, "Backspace", 2)]),
        .. Place(0, 2, [Wide(Key.Tab, "Tab", 1.5), .. Letters("QWERTYUIOP"), Cap(Key.OemOpenBrackets, "["), Cap(Key.OemCloseBrackets, "]"),
            Wide(Key.OemPipe, "\\", 1.5)]),
        .. Place(0, 3, [Wide(Key.CapsLock, "Caps", 1.75), .. Letters("ASDFGHJKL"), Cap(Key.OemSemicolon, ";"), Cap(Key.OemQuotes, "'"),
            Wide(Key.Enter, "Enter", 2.25)]),
        .. Place(0, 4, [Modifier(Key.LeftShift, "Shift", 2.25, KeyModifiers.Shift), .. Letters("ZXCVBNM"), Cap(Key.OemComma, ","),
            Cap(Key.OemPeriod, "."), Cap(Key.OemQuestion, "/"), Modifier(Key.RightShift, "Shift", 2.75, KeyModifiers.Shift)]),
        .. Place(0, 5, [Modifier(Key.LeftCtrl, "Ctrl", 1.5, KeyModifiers.Control), Wide(Key.LWin, "Win", 1.25),
            Modifier(Key.LeftAlt, "Alt", 1.25, KeyModifiers.Alt), Wide(Key.Space, "Space", 6.25),
            Modifier(Key.RightAlt, "Alt", 1.25, KeyModifiers.Alt), Wide(Key.RWin, "Win", 1.25), Wide(Key.Apps, "Menu", 0.75),
            Modifier(Key.RightCtrl, "Ctrl", 1.5, KeyModifiers.Control)]),

        .. Place(ArrowsX, 1, [Cap(Key.Insert, "Insert"), Cap(Key.Home, "Home"), Cap(Key.PageUp, "PgUp")]),
        .. Place(ArrowsX, 2, [Cap(Key.Delete, "Delete"), Cap(Key.End, "End"), Cap(Key.PageDown, "PgDn")]),
        .. Place(ArrowsX + 1, 4, [Cap(Key.Up, "↑")]),
        .. Place(ArrowsX, 5, [Cap(Key.Left, "←"), Cap(Key.Down, "↓"), Cap(Key.Right, "→")]),
    ];

    // Puts the keys side by side from X to the right.
    private static List<KeyboardKey> Place(double x, int row, IEnumerable<KeyboardKey> keys)
    {
        var placed = new List<KeyboardKey>();
        foreach (var key in keys)
        {
            placed.Add(key with { X = x, Row = row });
            x += key.Units;
        }

        return placed;
    }

    private static KeyboardKey Cap(Key key, string text) => Wide(key, text, 1);

    private static KeyboardKey Wide(Key key, string text, double units) => new(key, text, 0, 0, units);

    private static KeyboardKey Modifier(Key key, string text, double units, KeyModifiers modifier) =>
        Wide(key, text, units) with { Modifier = modifier };

    // Four function keys from the given number.
    private static IEnumerable<KeyboardKey> FunctionKeys(int first) =>
        Enumerable.Range(first, 4).Select(number => Cap(Key.F1 + (number - 1), $"F{number}"));

    private static IEnumerable<KeyboardKey> Digits(string digits) => digits.Select(digit => Cap(Key.D0 + (digit - '0'), digit.ToString()));

    private static IEnumerable<KeyboardKey> Letters(string letters) => letters.Select(letter => Cap(Key.A + (letter - 'A'), letter.ToString()));
}
