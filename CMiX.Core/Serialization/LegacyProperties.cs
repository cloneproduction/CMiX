// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;

namespace CMiX.Core.Serialization
{
    // Gives the properties of an old project file their new names and values.
    internal static class LegacyProperties
    {
        private const string SelectedOutputMappingID = "SelectedOutputMappingID";

        // The first of the nine output IDs of an old file. The last two digits count up.
        private const string OutputIdStart = "11223344-5566-7788-99aa-bbccddeeff";
        private const int FirstOutputId = 0x15;

        public static string Upgrade(JsonElement model) =>
            model.TryGetProperty(SelectedOutputMappingID, out _) ? Upgrade(JsonObject.Create(model)!) : model.GetRawText();

        private static string Upgrade(JsonObject model)
        {
            var id = model[SelectedOutputMappingID]!["Value"]?.GetValue<string>();
            model.Remove(SelectedOutputMappingID);
            model[nameof(CompositionModel.SelectedOutput)] = new JsonObject { ["Value"] = OutputNumberOf(id) };
            return model.ToJsonString();
        }

        // An ID that is not an output gives the first output.
        private static int OutputNumberOf(string id)
        {
            if (id == null || !id.StartsWith(OutputIdStart, StringComparison.OrdinalIgnoreCase))
                return 1;

            var number = Convert.ToInt32(id[OutputIdStart.Length..], 16) - FirstOutputId + 1;
            return number is >= 1 and <= Rendering.OutputMappingManager.SlotCount ? number : 1;
        }
    }
}
