// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Badges;

public sealed record KindCount(TreeCategory Category, int Count)
{
    public string Description => Count + " " + TreeCategories.Label(Category, Count);

    public string IconKey => TreeIcons.OfCategory(Category);

    public static KindCount OfItems(TreeCategory category, IEnumerable items)
    {
        if (items is ICollection collection)
            return new KindCount(category, collection.Count);

        return new KindCount(category, items.Cast<object>().Count());
    }
}
