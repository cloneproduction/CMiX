// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // One choice of one side of the window, as a row of a menu. The row is checked when the side shows the choice.
    public sealed class PanelChoiceRow : ObservableObject
    {
        public PanelChoiceRow(PanelChoice choice, IRelayCommand<PanelChoice> pickCommand)
        {
            Choice = choice;
            PickCommand = pickCommand;
        }

        public PanelChoice Choice { get; }

        // The command of the side. The row sends its choice as the parameter.
        public IRelayCommand<PanelChoice> PickCommand { get; }

        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            internal set => SetProperty(ref _isChecked, value);
        }
    }
}
