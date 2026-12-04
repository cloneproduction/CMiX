// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // Uses the main window when the view model is not the DataContext of a window.
    public class MainWindowDialogManager : DialogManager
    {
        public MainWindowDialogManager(IViewLocator viewLocator, IDialogFactory dialogFactory)
            : base(viewLocator: viewLocator, dialogFactory: dialogFactory)
        {
        }

        public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) =>
            base.FindViewByViewModel(viewModel) ?? GetMainWindow();
    }
}
