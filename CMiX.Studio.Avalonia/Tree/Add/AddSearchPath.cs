// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Tree.Add;

// What the search of an Add popup reads besides the shown name of an entry: its headers in the two languages, and its English name.
public static class AddSearchPath
{
    public static string? Of(string shownName, string englishName, params IEnumerable<string> headers)
    {
        var names = headers.Where(header => header.Length > 0).Distinct().ToList();
        if (englishName != shownName)
            names.Add(englishName);

        if (names.Count == 0)
            return null;

        return string.Join(' ', names);
    }
}
