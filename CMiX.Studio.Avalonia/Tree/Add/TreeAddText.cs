// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Add;

public static class TreeAddText
{
    private const int MostOwners = 2;

    // "Orbit: select a camera first". Null when no kind of row takes the type of the add.
    public static string? SelectFirst(TreeAdd add)
    {
        if (add.Type is not { } type)
            return null;

        var owners = TreeAddPlaces.OwnersOf(type).Take(MostOwners).Select(kind => UiText.Of(kind.LabelInText)).ToList();
        if (owners.Count == 0)
            return null;

        return UiText.Format("{0}: select {1} first", add.Header, owners.Aggregate((first, second) => UiText.Format("{0} or {1}", first, second)));
    }
}
