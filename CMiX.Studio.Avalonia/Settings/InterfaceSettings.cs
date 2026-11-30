// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Settings
{
    // The look of the Studio, in the same file. InterfaceState reads and writes it. Example:
    // { "Interface": { "ShowKeyHints": true, "LeftPanel": "Tree", "RightPanel": "Inspector", "LeftColumnShare": 0.5 } }
    public class InterfaceSettings
    {
        // The hint strip of the keys under the tree (KeyHintStrip).
        public bool ShowKeyHints { get; set; } = true;

        // The Name of the PanelChoice of the left side panel.
        public string LeftPanel { get; set; } = PanelChoice.Tree.Name;

        // The Name of the PanelChoice of the right side panel.
        public string RightPanel { get; set; } = PanelChoice.Inspector.Name;

        // The part of the width of the two side panels that the left panel takes, from 0 to 1.
        public double LeftColumnShare { get; set; } = 0.5;

        // The tree of areas of the window. With no tree, InterfaceState makes one from LeftPanel, RightPanel and LeftColumnShare.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AreaSettings? Areas { get; set; }

        // The keys that this build does not know. A save writes them back.
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
