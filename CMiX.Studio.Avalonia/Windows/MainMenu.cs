// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Windows
{
    public sealed partial class MainMenu : ObservableObject
    {
        public MainMenu(Preferences preferences)
        {
            Preferences = preferences;
        }

        // The Edit menu opens the Preferences window with this.
        public Preferences Preferences { get; }

        public event EventHandler? QuitRequested;

        // The menu view opens the About screen.
        public event EventHandler? AboutRequested;

        [RelayCommand]
        private void Quit() => QuitRequested?.Invoke(this, EventArgs.Empty);

        [RelayCommand]
        private void ShowAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);
    }
}
