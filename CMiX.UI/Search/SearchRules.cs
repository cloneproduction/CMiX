// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Text;

namespace CMiX.UI.Search;

// The rules of the search fields. The project tree looks for the whole query in a text (Matches).
// The lists and the drop-downs look for each word of the query, in any order (MatchesEveryWord). Case and white space in a text do not count.
public static class SearchRules
{
    public static bool Matches(string? query, string? text)
    {
        if (RemoveWhiteSpace(query).Length == 0)
            return true;

        return MatchIn(query, text).IsFound;
    }

    public static bool MatchesAny(string? query, string? first, string? second) =>
        Matches(query, first) || Matches(query, second);

    // Each word of the query matches at least one of the texts. A null text is skipped.
    public static bool MatchesEveryWord(string? query, params string?[] texts)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            var found = false;
            foreach (var text in texts)
            {
                if (text is not null && Matches(word, text))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return false;
        }

        return true;
    }

    // The letters of the text that the query matches, white space inside them included. An empty query marks no letter.
    public static SearchMatch MatchIn(string? query, string? text)
    {
        var letters = RemoveWhiteSpace(query);
        if (letters.Length == 0 || text is null)
            return SearchMatch.None;

        var compact = new StringBuilder(text.Length);
        var places = new int[text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
                continue;

            places[compact.Length] = i;
            compact.Append(text[i]);
        }

        var start = compact.ToString().IndexOf(letters, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return SearchMatch.None;

        var first = places[start];
        var last = places[start + letters.Length - 1];
        return new SearchMatch(first, last - first + 1);
    }

    private static string RemoveWhiteSpace(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var letters = new StringBuilder(value.Length);
        foreach (var letter in value)
        {
            if (!char.IsWhiteSpace(letter))
                letters.Append(letter);
        }

        return letters.ToString();
    }
}
