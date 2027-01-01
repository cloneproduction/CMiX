// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The model of start-page.json: the projects that the user opened.
public sealed class StartPageSettings
{
    public const string FileName = "start-page.json";

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CMiX", FileName);

    public List<RecentProjectSettings> RecentProjects { get; set; } = [];
}
