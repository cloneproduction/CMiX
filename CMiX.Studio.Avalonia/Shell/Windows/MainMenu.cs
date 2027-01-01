// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Windows;

public sealed partial class MainMenu : ObservableObject
{
    public MainMenu(Preferences preferences, ProjectRecovery recovery)
    {
        Preferences = preferences;
        Recovery = recovery;
    }

    // The Edit menu opens the Preferences window with this.
    public Preferences Preferences { get; }

    public ProjectRecovery Recovery { get; }

    public event EventHandler? QuitRequested;

    // The menu view opens the About screen.
    public event EventHandler? AboutRequested;

    [RelayCommand]
    private void Quit() => QuitRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ShowAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);
}
