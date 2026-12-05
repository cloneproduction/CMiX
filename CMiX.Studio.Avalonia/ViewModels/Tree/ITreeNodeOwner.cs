// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Processors;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
{
    internal interface ITreeNodeOwner
    {
        bool IsLoading { get; }

        VisibilityProcessor Visibility { get; }

        void RefreshSearch();

        void EntryExpandedChanged(TreeNode entry);

        void ListChanged();

        void NodeRemoved(TreeNode entry);

        void SelectFromModel(TreeNode entry);
    }
}
