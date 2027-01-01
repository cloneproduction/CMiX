// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Controls.Paths;
using CMiX.UI.FileDrop;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

public partial class SettingsStartPage : UserControl
{
    public SettingsStartPage()
    {
        InitializeComponent();
    }

    private void ProjectsFolderPath_PathChosen(object? sender, PathEventArgs e)
    {
        if (DataContext is StartPageState startPage)
            startPage.ChooseFolder(e.Path);
    }

    private void ProjectsFolderPath_PathsDropped(object? sender, PathsDroppedEventArgs e)
    {
        if (DataContext is StartPageState startPage && e.Paths.Count > 0)
            startPage.ChooseFolder(e.Paths[0]);
    }
}
