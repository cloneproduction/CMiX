// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The section Interface of studio-settings.json. Its shape does not change any more. Example:
// { "Interface": { "ShowKeyHints": true, "Language": "zh-Hans", "Areas": { ... } } }
public class StudioInterfaceSettings
{
    // The key hints in the footer of the main window (KeyHintStrip).
    public bool ShowKeyHints { get; set; } = true;

    // The start page at the start of the Studio (StartPage).
    public bool ShowStartPage { get; set; } = true;

    // The render list in the Log after each change (RenderStepLog).
    public bool LogRenderList { get; set; }

    // How many engines the list of the Network panel shows.
    public int EngineListCount { get; set; } = 10;

    // The code of a LanguageChoice. No key gives English.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; set; }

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
