// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Support;

// The names that stay in English in every language.
internal static class NamesInEnglish
{
    private static readonly (string Reason, string[] Names)[] NotTranslated =
    [
        ("the name of a product or of a format",
            ["CMiX", "Redis", "Spout", "HAP", "BlueIOT", "LISA", "RGB", "HSV", "LUT", "FFT", "LFO", "BPM", "FPS", "HSL", "CMYK", "CRT", "LED", "sRGB", "Oklab"]),
        ("the name of a number of a computer, with its unit", ["GPU", "GPU %", "VRAM", "VRAM GB", "CPU", "CPU %"]),
        ("the name of the company, in the line of the copyright", ["© 2026 CloneProduction Shanghai Company Limited"]),
        ("the name of a person or of an algorithm", ["Sobel", "Aie Kick", "Reinhard", "Kuwahara", "Papari"]),
        ("the name of a game console", ["PS1"]),
        ("the name of the vvvv library that a preset copies", ["Addon"]),
        ("the name of a Greek letter", ["Phi"]),
        ("a value of the watch of a visitor",
            ["Heart Rate", "HeartRate", "Temperature", "Conductivity", "ETemp", "BlueIOT Pos X", "BlueIOT Pos Y", "BlueIOTPosX", "BlueIOTPosY"]),
        ("an axis letter", ["X", "Y", "Z", "W"]),
        ("a letter of HSV, and V is also the second axis of a texture", ["H", "V"]),
        ("the letter of the solo button, as on a mixer", ["S"]),
        ("the name of a font", ["Arial"]),
        ("the letter of a color channel", ["M", "R", "G", "B", "A"]),
    ];

    // The names of the keys are English in every language.
    private static readonly string[] Keys =
    [
        "Ctrl", "Shift", "Alt", "Escape", "Enter", "Return", "Tab", "Delete", "Space", "Up", "Down", "Left", "Right",
        "Esc", "Backspace", "Alt Gr", "Caps", "Win", "Menu", "Insert", "Home", "End", "PgUp", "PgDn",
    ];

    private static readonly string[] Units = ["ms", "fps"];

    // An enum value writes a format as Hap and Lut.
    public static bool Contains(string text) =>
        NotTranslated.Any(group => group.Names.Contains(text, StringComparer.OrdinalIgnoreCase));

    // Call it only for a key hint, a key box or a drawn key: Shift and Delete are also words of CMiX. "Ctrl+A" is a gesture, "Ctrl+Wheel" is not.
    public static bool IsGesture(string text) => text.Split('+').All(IsKey);

    // A number and the sign of its unit, as 20 ms.
    public static bool IsNumberWithUnit(string text)
    {
        var parts = text.Split(' ');
        return parts.Length == 2 && double.TryParse(parts[0], out _) && Units.Contains(parts[1]);
    }

    private static bool IsKey(string part) => Keys.Contains(part) || part.Length == 1 || IsFunctionKey(part) || part.StartsWith("Oem", StringComparison.Ordinal);

    private static bool IsFunctionKey(string part) => part.StartsWith('F') && int.TryParse(part[1..], out _);
}
