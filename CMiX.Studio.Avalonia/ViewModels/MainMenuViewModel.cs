// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    public sealed partial class MainMenuViewModel : ObservableObject
    {
        public event EventHandler? QuitRequested;

        // The menu view opens the About screen.
        public event EventHandler? AboutRequested;

        [RelayCommand]
        private void Quit() => QuitRequested?.Invoke(this, EventArgs.Empty);

        [RelayCommand]
        private void ShowAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);
    }
}
