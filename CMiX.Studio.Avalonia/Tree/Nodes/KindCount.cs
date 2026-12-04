// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    public sealed record KindCount(TreeCategory Category, int Count)
    {
        public string Description => Count + " " + TreeCategories.Label(Category, Count);

        public string IconKey => TreeIcons.OfCategory(Category);
    }
}
