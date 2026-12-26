// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Entries;

public static class TreeEntryIcons
{
    public const string GroupKey = "Folder";

    // A marker with no node shows the icon of the item that the drop makes.
    public static string KeyOf(TreeEntry entry) => entry.Node?.EntryIconKey ?? IconOfNewItem(entry) ?? GroupKey;

    private static string? IconOfNewItem(TreeEntry entry) => entry.NewItemType is { } type ? TreeIcons.OfType(type) : null;
}
