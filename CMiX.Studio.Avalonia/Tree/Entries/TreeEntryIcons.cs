// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    public static class TreeEntryIcons
    {
        public const string GroupKey = "Folder";

        public static string KeyOf(TreeEntry entry) => entry.IsGroup ? GroupKey : entry.Node?.EntryIconKey ?? GroupKey;
    }
}
