// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Serialization
{
    // Gives the properties of an old project file their new names and values.
    internal static class LegacyProperties
    {
        private const string SelectedOutputMappingID = "SelectedOutputMappingID";

        // The first of the nine output IDs of an old file. The last two digits count up.
        private const string OutputIdStart = "11223344-5566-7788-99aa-bbccddeeff";
        private const int FirstOutputId = 0x15;

        // An item of an old file holds its name, its hidden state and its solo in this property.
        private const string PrefabService = "PrefabService";

        public static string Upgrade(JsonElement model) =>
            IsOld(model) ? Upgrade(JsonObject.Create(model)!).ToJsonString() : model.GetRawText();

        private static bool IsOld(JsonElement model) =>
            model.TryGetProperty(PrefabService, out _) || model.TryGetProperty(SelectedOutputMappingID, out _);

        private static JsonObject Upgrade(JsonObject model)
        {
            if (model.ContainsKey(PrefabService))
                UpgradePrefabService(model);
            if (model.ContainsKey(SelectedOutputMappingID))
                UpgradeOutput(model);
            return model;
        }

        private static void UpgradePrefabService(JsonObject model)
        {
            Move("Name", nameof(IPrefabModel.Name));
            Move("Visibility", nameof(IPrefabModel.Hidden));
            Move("Solo", nameof(IPrefabModel.Solo));
            model.Remove(PrefabService);

            void Move(string oldName, string name)
            {
                if (model[PrefabService]?[oldName] is { } value)
                    model[name] = value.DeepClone();
            }
        }

        private static void UpgradeOutput(JsonObject model)
        {
            var id = model[SelectedOutputMappingID]!["Value"]?.GetValue<string>();
            model.Remove(SelectedOutputMappingID);
            model[nameof(CompositionModel.SelectedOutput)] = new JsonObject { ["Value"] = OutputNumberOf(id) };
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
