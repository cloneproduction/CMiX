// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Badges;

public sealed record KindCount(TreeCategory Category, int Count)
{
    // In the language of the application, for example "2 Filters". KindCountsToTextConverter reads it again after a change of language.
    public string Description => UiText.Format("{0} {1}", Count, UiText.Of(TreeCategories.Label(Category, Count)));

    public string IconKey => TreeIcons.OfCategory(Category);

    public static KindCount OfItems(TreeCategory category, IEnumerable items)
    {
        if (items is ICollection collection)
            return new KindCount(category, collection.Count);

        return new KindCount(category, items.Cast<object>().Count());
    }
}
