// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Language;

namespace CMiX.UI.KeyHints;

// The text of a key of a hint in the language of the user. A mouse word is translated and the name of a key is not: Ctrl+Wheel gives Ctrl+滚轮.
public static class KeyText
{
    private const char Plus = '+';

    public static string Of(string key) => string.Join(Plus, key.Split(Plus).Select(PartOf));

    public static string CapitalsOf(string key) => string.Join(Plus, key.Split(Plus).Select(CapitalsOfPart));

    // The name of a key is English, so it gets the English capitals in every language: SHIFT.
    private static string CapitalsOfPart(string part)
    {
        var shown = PartOf(part);
        if (shown == part)
            return part.ToUpperInvariant();

        return UiText.ToUpper(shown);
    }

    // The mouse words. Every other part is the name of a key, also when the table has the word: Shift, Space.
    private static string PartOf(string part) => part switch
    {
        "Click" => UiText.Of("Click"),
        "Right click" => UiText.Of("Right click"),
        "Double click" => UiText.Of("Double click"),
        "Drag" => UiText.Of("Drag"),
        "Wheel" => UiText.Of("Wheel"),
        "Arrows" => UiText.Of("Arrows"),
        _ => part,
    };
}
