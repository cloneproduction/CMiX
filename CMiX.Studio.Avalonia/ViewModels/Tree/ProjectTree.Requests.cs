// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
{
    public sealed partial class ProjectTree
    {
        [RelayCommand(CanExecute = nameof(CanRunSearchKey))]
        public void FocusTree() => Views.ActiveView()?.FocusTree();

        public event EventHandler? SearchFocusRequested;
    }
}
