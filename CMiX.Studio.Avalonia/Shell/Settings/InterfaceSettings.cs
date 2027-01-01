// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The section Interface of preferences.json. Example: { "Interface": { "ShowKeyHints": true, "Language": "zh-Hans" } }
public class InterfaceSettings
{
    // The key hints in the footer of the main window (KeyHintStrip).
    public bool ShowKeyHints { get; set; } = true;

    // The start page at the start of the Studio (StartPage).
    public bool ShowStartPage { get; set; } = true;

    // The render list in the Log after each change (RenderStepLog).
    public bool LogRenderList { get; set; }

    // The code of a LanguageChoice. No key gives English.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; set; }

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
