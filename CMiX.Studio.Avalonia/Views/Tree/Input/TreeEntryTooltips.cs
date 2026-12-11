// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    // The tooltips of the entries of the tree. It owns one TreeTooltips, made when the view first goes into the visual tree.
    internal sealed class TreeEntryTooltips : TreeBehavior
    {
        private TreeTooltips? tooltips;

        public TreeTooltips Tooltips => Owned();

        protected override void OnAttachedToVisualTree()
        {
            Owned();
            base.OnAttachedToVisualTree();
        }

        private TreeTooltips Owned() => tooltips ??= new TreeTooltips(Context.Entries);
    }
}
