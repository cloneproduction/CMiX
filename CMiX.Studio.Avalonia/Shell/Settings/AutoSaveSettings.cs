// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The section AutoSave of studio-settings.json. Example: { "AutoSave": { "IsEnabled": true, "Minutes": 2, "Folder": "" } }
public class AutoSaveSettings
{
    public bool IsEnabled { get; set; } = true;

    public int Minutes { get; set; } = 2;

    // The folder that the user chose for the copies. When it is empty, AutoSaveFolder gives the temp folder.
    public string Folder { get; set; } = "";

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
