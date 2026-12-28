// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;

namespace CMiX.UI.Language;

// The words of one language. The key is the English text, in upper or lower case. "Command|Add" is the word "Add" with a context.
public sealed class TextTable
{
    private const char ContextMark = '|';

    // The table with no words: each text stays English.
    public static readonly TextTable English = new(new Dictionary<string, string>());

    private readonly FrozenDictionary<string, string> words;

    public TextTable(IEnumerable<KeyValuePair<string, string>> words)
    {
        this.words = words.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    // The language of the words. It gives their order from A to Z.
    public CultureInfo Culture { get; init; } = CultureInfo.GetCultureInfo("en");

    public string Of(string? english)
    {
        if (string.IsNullOrEmpty(english))
            return "";

        return WordOf(english) ?? WithoutContext(english);
    }

    private string? WordOf(string text)
    {
        if (words.TryGetValue(text, out var word) || words.TryGetValue(WithoutContext(text), out word))
            return word;

        var start = LastPartStart(text);
        if (start <= 0)
            return null;

        var rest = WordOf(text[..start]);
        if (rest is null)
            return null;

        return rest + text[start..];
    }

    private static string WithoutContext(string text) => text[(text.IndexOf(ContextMark) + 1)..];

    // The place of the separator before an axis letter (" X") or a number (" 2", ".001"), else -1.
    private static int LastPartStart(string text)
    {
        if (text.Length >= 2 && text[^1] is 'X' or 'Y' or 'Z' or 'W' && text[^2] == ' ')
            return text.Length - 2;

        var separator = text.Length - 1;
        while (separator >= 0 && char.IsAsciiDigit(text[separator]))
            separator--;

        var hasDigits = separator < text.Length - 1;
        if (hasDigits && separator >= 0 && text[separator] is ' ' or '.')
            return separator;

        return -1;
    }
}
