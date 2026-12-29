// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Text;

namespace CMiX.UI.Search;

// The rules of the search fields. The project tree looks for the whole query in a text (Matches).
// The lists and the drop-downs look for each word of the query, in any order (MatchesEveryWord). A list with groups also
// ranks its entries (RankOf). Case, white space and the marks of the Turkish letters do not count.
public static class SearchRules
{
    public static bool Matches(string? query, string? text)
    {
        if (LettersOf(query).Length == 0)
            return true;

        return MatchIn(query, text).IsFound;
    }

    // Each word of the query matches at least one of the texts. A null text is skipped.
    public static bool MatchesEveryWord(string? query, params string?[] texts)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        foreach (var word in WordsOf(query))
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

    // The rank of an entry of a list. The English name is a name in every language. The path holds the headers above the entry.
    public static SearchRank RankOf(string? query, string? name, string? englishName, string? path)
    {
        var rank = RankOfName(query, name);
        var englishRank = RankOfName(query, englishName);
        if (englishRank < rank)
            rank = englishRank;

        if (rank != SearchRank.None)
            return rank;

        // One word can be in the name and the other in the English name.
        if (MatchesEveryWord(query, name, englishName))
            return SearchRank.PartOfName;

        return MatchesEveryWord(query, name, englishName, path) ? SearchRank.Path : SearchRank.None;
    }

    private static SearchRank RankOfName(string? query, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return SearchRank.None;

        var letters = LettersOf(query);
        var nameWords = WordsOf(name);
        var nameLetters = string.Concat(nameWords);
        if (nameLetters.Equals(letters, StringComparison.OrdinalIgnoreCase))
            return SearchRank.WholeName;

        if (StartsWith(nameLetters, letters))
            return SearchRank.StartOfName;

        if (StartsAtAWord(nameWords, letters) || WordsOf(query).All(word => StartsAtAWord(nameWords, word)))
            return SearchRank.StartOfWord;

        if (letters.Length > 1 && StartsWith(InitialsOf(nameWords), letters))
            return SearchRank.Initials;

        return MatchesEveryWord(query, name) ? SearchRank.PartOfName : SearchRank.None;
    }

    // The letters can go on into the next words: "blurgl" starts at a word of Motion Blur Glow.
    private static bool StartsAtAWord(string[] words, string letters)
    {
        for (var i = 0; i < words.Length; i++)
        {
            if (StartsWith(string.Concat(words[i..]), letters))
                return true;
        }

        return false;
    }

    private static string InitialsOf(string[] words) => string.Concat(words.Select(word => word[0]));

    private static bool StartsWith(string text, string start) => text.StartsWith(start, StringComparison.OrdinalIgnoreCase);

    private static string[] WordsOf(string? text) =>
        (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(LettersOf).ToArray();

    // The letters of the text that the query matches, white space inside them included. An empty query marks no letter.
    public static SearchMatch MatchIn(string? query, string? text)
    {
        var letters = LettersOf(query);
        if (letters.Length == 0 || text is null)
            return SearchMatch.None;

        var compact = new StringBuilder(text.Length);
        var places = new int[text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
                continue;

            places[compact.Length] = i;
            compact.Append(WithoutMark(text[i]));
        }

        var start = compact.ToString().IndexOf(letters, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return SearchMatch.None;

        var first = places[start];
        var last = places[start + letters.Length - 1];
        return new SearchMatch(first, last - first + 1);
    }

    // The letters that a search compares. A list that searches the same texts again and again can keep them, and then only compare.
    public static string LettersOf(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var letters = new StringBuilder(value.Length);
        foreach (var letter in value)
        {
            if (!char.IsWhiteSpace(letter))
                letters.Append(WithoutMark(letter));
        }

        return letters.ToString();
    }

    // A keyboard of another language has no ş, and .NET does not see İ and ı as an i.
    private static char WithoutMark(char letter) => letter switch
    {
        'İ' or 'ı' => 'i',
        'Ş' or 'ş' => 's',
        'Ğ' or 'ğ' => 'g',
        'Ç' or 'ç' => 'c',
        'Ö' or 'ö' => 'o',
        'Ü' or 'ü' => 'u',
        _ => letter,
    };
}
