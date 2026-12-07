// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Settings
{
    // The look of the Studio, in the same file. InterfaceState reads and writes it. Example:
    // { "Interface": { "ShowKeyHints": true, "Areas": { ... } } }
    public class InterfaceSettings
    {
        // The hint strip of the keys under the tree (KeyHintStrip).
        public bool ShowKeyHints { get; set; } = true;

        // The tree of areas of the window. With no tree, InterfaceState makes the default tree.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AreaSettings? Areas { get; set; }

        // The keys that this build does not know. A save writes them back.
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
