// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The sync state, in the title bar and in the bar of the Network panel. It is a button only when the user can resolve the sync.
public partial class ButtonSyncStatus : UserControl
{
    public ButtonSyncStatus()
    {
        InitializeComponent();
        syncButton.PropertyChanged += OnSyncButtonChanged;
    }

    // The menu Resolve Sync acts on the store, so it closes with the state that allows it.
    private void OnSyncButtonChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && !syncButton.IsVisible)
            syncButton.Flyout?.Hide();
    }
}
