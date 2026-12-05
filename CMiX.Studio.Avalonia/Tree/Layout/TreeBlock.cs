// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Layout
{
    // The entries that one move takes, in tree order, with the pressed entry among them.
    public sealed record TreeBlock(IReadOnlyList<TreeEntry> Entries, TreeEntry Pressed)
    {
        public static TreeBlock Of(TreeEntry entry) => new(new[] { entry }, entry);
    }
}
