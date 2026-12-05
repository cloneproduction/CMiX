// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later


using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Layout
{
    // An entry spans the full width of the panel, so the place has no x and no width.
    public sealed record TreePlace(TreeEntryKey Key, double Y, double EntryHeight, double AreaHeight, int Depth, double Indent, bool CanToggle);
}
