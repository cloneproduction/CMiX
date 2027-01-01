// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of the user on pages. Each page binds a state that exists and copies no value.
public sealed partial class Preferences : ObservableObject
{
    public Preferences(InterfaceState interfaceState, AutoSaveState autoSave, ShortcutTable shortcuts, SyncSetup sync,
                       StartPageState startPage)
    {
        Interface = interfaceState;
        AutoSave = autoSave;
        Shortcuts = shortcuts;
        Sync = sync;
        StartPage = startPage;
    }

    public InterfaceState Interface { get; }

    public AutoSaveState AutoSave { get; }

    public ShortcutTable Shortcuts { get; }

    public SyncSetup Sync { get; }

    public StartPageState StartPage { get; }

    [ObservableProperty]
    private PreferencesPage page = PreferencesPage.Interface;

    // The view shows the window on this event.
    public event EventHandler? OpenRequested;

    // Opens on the page that was open last.
    [RelayCommand]
    private void Open() => OpenRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void OpenPage(PreferencesPage target)
    {
        Page = target;
        Open();
    }
}
