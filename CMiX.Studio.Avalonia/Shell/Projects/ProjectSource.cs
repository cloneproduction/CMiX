// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Where the projects of the start page come from: the last opened ones, or the projects folder.
public enum ProjectSource
{
    Recent,
    [Description("Projects Folder")]
    Folder
}
