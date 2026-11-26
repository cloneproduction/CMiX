// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.ViewModels.ListTree
{
    public static class ListTreeIcons
    {
        public const string GroupKey = "Folder";

        public static string KeyOf(ListTreeRow row) => row.IsGroup ? GroupKey : row.Node?.IconKey ?? GroupKey;

        // The key that the row of the node shows in the tree.
        public static string KeyOf(TreeNode node) => node.Group != null ? GroupKey : node.IconKey;
    }
}
