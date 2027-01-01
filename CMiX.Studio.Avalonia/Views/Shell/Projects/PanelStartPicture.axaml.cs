// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The top of the start page: the picture of one project, its name and the buttons.
public partial class PanelStartPicture : UserControl
{
    public PanelStartPicture()
    {
        InitializeComponent();
        versionText.Text = DialogAbout.VersionOf(typeof(DialogAbout).Assembly);
    }
}
