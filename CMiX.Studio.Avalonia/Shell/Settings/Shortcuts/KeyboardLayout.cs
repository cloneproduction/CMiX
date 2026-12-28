// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The keys of a keyboard with no number pad, and the place of each one, in the language of the user.
public static class KeyboardLayout
{
    // The left side of the block of the arrows. The main block ends at 15.
    private const double ArrowsX = 15.25;

    // The place of the key next to Enter, and of the key next to the left Shift that only a European keyboard has.
    private const uint BesideEnter = 0x2B;
    private const uint BesideLeftShift = 0x56;

    public static IReadOnlyList<KeyboardKey> Of(IKeyboardLanguage language) =>
    [
        .. Place(0, 0, [Cap(Key.Escape, "Esc")]),
        .. Place(2, 0, FunctionKeys(1)),
        .. Place(6.5, 0, FunctionKeys(5)),
        .. Place(11, 0, FunctionKeys(9)),

        .. Place(0, 1, [.. Caps(language, 0x29, 1), .. Caps(language, 0x02, 12), Wide(Key.Back, "Backspace", 2)]),
        .. IsAmerican(language) ? AmericanRows(language) : EuropeanRows(language),

        .. Place(ArrowsX, 1, [Cap(Key.Insert, "Insert"), Cap(Key.Home, "Home"), Cap(Key.PageUp, "PgUp")]),
        .. Place(ArrowsX, 2, [Cap(Key.Delete, "Delete"), Cap(Key.End, "End"), Cap(Key.PageDown, "PgDn")]),
        .. Place(ArrowsX + 1, 4, [Cap(Key.Up, "↑")]),
        .. Place(ArrowsX, 5, [Cap(Key.Left, "←"), Cap(Key.Down, "↓"), Cap(Key.Right, "→")]),
    ];

    // Windows knows the language and not the shape. The key next to Enter has the sign \ only on a keyboard of the American shape.
    private static bool IsAmerican(IKeyboardLanguage language) => language.TextOf(language.KeyAt(BesideEnter)) == "\\";

    private static IEnumerable<KeyboardKey> AmericanRows(IKeyboardLanguage language) =>
    [
        .. Place(0, 2, [Wide(Key.Tab, "Tab", 1.5), .. Caps(language, 0x10, 12), .. Caps(language, BesideEnter, 1).Select(key => key with { Units = 1.5 })]),
        .. Place(0, 3, [Wide(Key.CapsLock, "Caps", 1.75), .. Caps(language, 0x1E, 11), Wide(Key.Enter, "Enter", 2.25)]),
        .. Place(0, 4, [Modifier(Key.LeftShift, "Shift", 2.25, KeyModifiers.Shift), .. Caps(language, 0x2C, 10),
            Modifier(Key.RightShift, "Shift", 2.75, KeyModifiers.Shift)]),
        .. BottomRow(Modifier(Key.RightAlt, "Alt", 1.25, KeyModifiers.Alt)),
    ];

    // Enter is two rows high. Alt Gr writes a sign, so it is not a modifier key.
    private static IEnumerable<KeyboardKey> EuropeanRows(IKeyboardLanguage language) =>
    [
        .. Place(0, 2, [Wide(Key.Tab, "Tab", 1.5), .. Caps(language, 0x10, 12)]),
        .. Place(13.75, 2, [Wide(Key.Enter, "Enter", 1.25) with { Rows = 2 }]),
        .. Place(0, 3, [Wide(Key.CapsLock, "Caps", 1.75), .. Caps(language, 0x1E, 11), .. Caps(language, BesideEnter, 1)]),
        .. Place(0, 4, [Modifier(Key.LeftShift, "Shift", 1.25, KeyModifiers.Shift), .. Caps(language, BesideLeftShift, 1), .. Caps(language, 0x2C, 10),
            Modifier(Key.RightShift, "Shift", 2.75, KeyModifiers.Shift)]),
        .. BottomRow(Wide(Key.RightAlt, "Alt Gr", 1.25)),
    ];

    private static List<KeyboardKey> BottomRow(KeyboardKey rightOfSpace) =>
        Place(0, 5, [Modifier(Key.LeftCtrl, "Ctrl", 1.5, KeyModifiers.Control), Wide(Key.LWin, "Win", 1.25),
            Modifier(Key.LeftAlt, "Alt", 1.25, KeyModifiers.Alt), Wide(Key.Space, "Space", 6.25),
            rightOfSpace, Wide(Key.RWin, "Win", 1.25), Wide(Key.Apps, "Menu", 0.75),
            Modifier(Key.RightCtrl, "Ctrl", 1.5, KeyModifiers.Control)]);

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

    // The keys side by side from the given place, in the language of the user.
    private static IEnumerable<KeyboardKey> Caps(IKeyboardLanguage language, uint firstScanCode, int count)
    {
        for (var place = firstScanCode; place < firstScanCode + count; place++)
        {
            var key = language.KeyAt(place);
            yield return Cap(key, language.TextOf(key));
        }
    }
}
