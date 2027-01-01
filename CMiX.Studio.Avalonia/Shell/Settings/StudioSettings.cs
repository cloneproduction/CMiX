// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of the Studio in studio-settings.json: the interface and the autosave. docs/DEVELOPMENT.md shows the file.
public class StudioSettings
{
    public const string FileName = "studio-settings.json";

    // The connection of a file from before connection.json. Only FirstSettings uses it.
    public RedisSettings Redis { get; set; } = new();

    public StudioInterfaceSettings Interface { get; set; } = new();

    public AutoSaveSettings AutoSave { get; set; } = new();

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
