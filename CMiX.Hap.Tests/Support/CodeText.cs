// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text;

namespace CMiX.Hap.Tests.Support;

// Removes comments and string literals, so a scan reads only code.
internal static class CodeText
{
    public static string Strip(string text)
    {
        var result = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            if (StartsWith(text, i, "//"))
                i = SkipTo(text, i, "\n", false);
            else if (StartsWith(text, i, "/*"))
                i = SkipTo(text, i, "*/", true);
            else if (StartsWith(text, i, "@\""))
                i = SkipVerbatim(text, i + 2);
            else if (text[i] == '"')
                i = SkipQuoted(text, i + 1, '"');
            else if (text[i] == '\'')
                i = SkipQuoted(text, i + 1, '\'');
            else
                result.Append(text[i++]);
        }
        return result.ToString();
    }

    private static bool StartsWith(string text, int index, string value) =>
        string.CompareOrdinal(text, index, value, 0, value.Length) == 0;

    private static int SkipTo(string text, int index, string end, bool includeEnd)
    {
        var found = text.IndexOf(end, index, StringComparison.Ordinal);
        if (found < 0)
            return text.Length;
        if (includeEnd)
            return found + end.Length;
        return found;
    }

    private static int SkipQuoted(string text, int index, char quote)
    {
        while (index < text.Length && text[index] != quote)
        {
            if (text[index] == '\\')
                index++;
            index++;
        }
        return index + 1;
    }

    private static int SkipVerbatim(string text, int index)
    {
        while (index < text.Length)
        {
            if (text[index] == '"' && index + 1 < text.Length && text[index + 1] == '"')
                index += 2;
            else if (text[index] == '"')
                return index + 1;
            else
                index++;
        }
        return index;
    }
}
