// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Presets
{
    // Two models with the same pins, Blend and modulators give the same fingerprint, whatever their IDs, name and selection.
    // The selector of the Studio compares it to show the modified dot.
    public static class PresetFingerprint
    {
        private static readonly Regex Guids = new(ControlCloner.GuidPattern, RegexOptions.Compiled);

        public static string Of(IControlModel model)
        {
            var node = JsonSerializer.SerializeToNode(model, typeof(IControlModel), ProjectSerializer.Options)!;
            if (node is JsonObject root)
            {
                root.Remove("PrefabService");
                root.Remove("PresetName");
            }
            RemoveSelection(node);

            return Guids.Replace(node.ToJsonString(), string.Empty);
        }

        // The selected index of a list is state, not data: a new model has 0, an empty live list has -1.
        private static void RemoveSelection(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                obj.Remove("SelectedIndex");
                foreach (var property in obj)
                    if (property.Value != null) RemoveSelection(property.Value);
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    if (child != null) RemoveSelection(child);
            }
        }
    }
}
