// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The model of start-page.json: the projects that the user opened or pinned, and the folder of the projects.
public sealed class StartPageSettings
{
    public const string FileName = "start-page.json";

    public List<RecentProjectSettings> RecentProjects { get; set; } = [];

    public List<string> PinnedProjects { get; set; } = [];

    // When it is empty, the user chose no folder.
    public string ProjectsFolder { get; set; } = "";

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
