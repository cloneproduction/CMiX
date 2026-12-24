// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Controls.Paths;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

public partial class SettingsAutoSave : UserControl
{
    public SettingsAutoSave()
    {
        InitializeComponent();
    }

    private void FolderPath_PathChosen(object? sender, PathEventArgs e)
    {
        if (DataContext is AutoSaveState autoSave)
            autoSave.ChooseFolder(e.Path);
    }
}
