// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Search
{
    // The letters of a text that a search query matches, as the text is written.
    public readonly record struct SearchMatch(int Start, int Length)
    {
        public static readonly SearchMatch None = new(-1, 0);

        public bool IsFound => Start >= 0;
    }
}
