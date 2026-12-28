// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A keyboard language that does not depend on Windows: US, German or French, as the keyboard files of Windows have them.
internal sealed class FakeKeyboardLanguage : IKeyboardLanguage
{
    private const uint BesideBackquote = 0x02;

    private readonly Dictionary<uint, Key> places = [];
    private readonly Dictionary<Key, string> signs = [];

    // The US keyboard.
    public FakeKeyboardLanguage()
    {
        PickAmerican();
    }

    public nint Id { get; private set; }

    public Key KeyAt(uint scanCode) => places.GetValueOrDefault(scanCode, Key.None);

    public string TextOf(Key key) => key switch
    {
        Key.None => string.Empty,
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        _ => signs.TryGetValue(key, out var sign) ? sign : key.ToString(),
    };

    public void PickAmerican() => Pick("QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM",
        [(0x29, Key.Oem3, "`"), (0x0C, Key.OemMinus, "-"), (0x0D, Key.OemPlus, "="), (0x1A, Key.Oem4, "["), (0x1B, Key.Oem6, "]"),
            (0x27, Key.Oem1, ";"), (0x28, Key.Oem7, "'"), (0x2B, Key.Oem5, "\\"), (0x33, Key.OemComma, ","), (0x34, Key.OemPeriod, "."),
            (0x35, Key.Oem2, "/"), (0x56, Key.Oem102, "\\")]);

    public void PickGerman() => Pick("QWERTZUIOP", "ASDFGHJKL", "YXCVBNM",
        [(0x29, Key.Oem5, "^"), (0x0C, Key.Oem4, "ß"), (0x0D, Key.Oem6, "´"), (0x1A, Key.Oem1, "ü"), (0x1B, Key.OemPlus, "+"),
            (0x27, Key.Oem3, "ö"), (0x28, Key.Oem7, "ä"), (0x2B, Key.Oem2, "#"), (0x33, Key.OemComma, ","), (0x34, Key.OemPeriod, "."),
            (0x35, Key.OemMinus, "-"), (0x56, Key.Oem102, "<")]);

    public void PickFrench() => Pick("AZERTYUIOP", "QSDFGHJKLM", "WXCVBN",
        [(0x29, Key.Oem7, "²"), (0x0C, Key.Oem4, ")"), (0x0D, Key.OemPlus, "="), (0x1A, Key.Oem6, "^"), (0x1B, Key.Oem1, "$"),
            (0x28, Key.Oem3, "ù"), (0x2B, Key.Oem5, "*"), (0x32, Key.OemComma, ","), (0x33, Key.OemPeriod, ";"), (0x34, Key.Oem2, ":"),
            (0x35, Key.Oem8, "!"), (0x56, Key.Oem102, "<")]);

    private void Pick(string first, string second, string third, (uint Place, Key Key, string Sign)[] signKeys)
    {
        places.Clear();
        signs.Clear();
        PutLetters(0x10, first);
        PutLetters(0x1E, second);
        PutLetters(0x2C, third);
        for (var digit = 1; digit <= 10; digit++)
            places[BesideBackquote + (uint)digit - 1] = Key.D0 + digit % 10;

        foreach (var (place, key, sign) in signKeys)
        {
            places[place] = key;
            signs[key] = sign;
        }

        Id++;
    }

    private void PutLetters(uint firstPlace, string letters)
    {
        foreach (var letter in letters)
            places[firstPlace++] = Key.A + (letter - 'A');
    }
}
