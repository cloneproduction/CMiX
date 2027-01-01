// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The state of the window in state.json. Example: { "EngineListCount": 10, "Areas": { ... }, "RecentAdds": [ ... ] }
public class StateSettings
{
    public const string FileName = "state.json";

    // How many engines the list of the Network panel shows.
    public int EngineListCount { get; set; } = 10;

    // The tree of areas of the window. With no tree, InterfaceState makes the default tree.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AreaSettings? Areas { get; set; }

    // The ids of the last types that the user added, newest first. RecentAddsState reads and writes it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? RecentAdds { get; set; }

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
