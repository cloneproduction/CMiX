// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Search;

// How well a query matches an entry of a list, the best first.
public enum SearchRank
{
    WholeName,
    StartOfName,
    StartOfWord,
    Initials,
    PartOfName,

    // A word of the query is only in the path.
    Path,

    None
}
