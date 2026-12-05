// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Presets
{
    // Two models with the same pins, Blend and modulators give the same fingerprint, whatever their IDs and name.
    // The selector of the Studio compares it to show the modified dot.
    public static class PresetFingerprint
    {
        public static string Of(IControlModel model)
        {
            var json = JsonSerializer.Serialize(model, typeof(IControlModel), ProjectSerializer.Options);
            var node = JsonNode.Parse(json)!;
            if (node is JsonObject root)
                root.Remove("PrefabService");

            return Regex.Replace(node.ToJsonString(), ControlCloner.GuidPattern, string.Empty);
        }
    }
}
