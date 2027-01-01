// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The shape of studio-settings.json, the file from before connection.json, preferences.json and state.json.
// Only FirstSettings reads it. Nothing writes it.
public class StudioSettings
{
    public const string FileName = "studio-settings.json";

    // Goes into connection.json.
    public RedisSettings Redis { get; set; } = new();

    // The preferences go into preferences.json, the areas, the last added types and the engine count into state.json.
    public StudioInterfaceSettings Interface { get; set; } = new();

    // Goes into preferences.json.
    public AutoSaveSettings AutoSave { get; set; } = new();

    // The keys that this build does not know. They stay in the old file.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
