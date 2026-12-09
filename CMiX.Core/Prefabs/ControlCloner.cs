// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Prefabs
{
    // Makes a deep copy of a model with new ids. A reference inside the copy follows the new id, one outside it stays.
    public static class ControlCloner
    {
        internal const string GuidPattern = @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";

        public static T CloneWithNewGuids<T>(T model) where T : IControlModel =>
            (T)CloneWithNewGuids((IControlModel)model);

        // The copy keeps the runtime type of the model, so a layer model gives a layer model.
        public static IControlModel CloneWithNewGuids(IControlModel model)
        {
            var type = model.GetType();
            var json = ReplaceOwnGuids(JsonSerializer.Serialize(model, type, ProjectSerializer.Options));

            return (IControlModel)JsonSerializer.Deserialize(json, type, ProjectSerializer.Options)
                ?? throw new InvalidOperationException($"Failed to clone {type.Name}: deserialization returned null.");
        }

        // Makes a copy with new ids, then gives each id the id at the same place in the live model.
        // The items of a list keep their new ids, so a value that points to an item points to the new item.
        public static IControlModel CloneWithIdsOf(IControlModel model, IControlModel live)
        {
            var type = model.GetType();
            var clone = JsonNode.Parse(ReplaceOwnGuids(JsonSerializer.Serialize(model, type, ProjectSerializer.Options)))!;
            TakeIds(clone, JsonSerializer.SerializeToNode(live, live.GetType(), ProjectSerializer.Options));

            return (IControlModel)JsonSerializer.Deserialize(clone.ToJsonString(), type, ProjectSerializer.Options)
                ?? throw new InvalidOperationException($"Failed to clone {type.Name}: deserialization returned null.");
        }

        private static void TakeIds(JsonNode clone, JsonNode live)
        {
            if (clone is JsonObject cloneObject && live is JsonObject liveObject)
            {
                foreach (var pair in cloneObject.ToList())
                {
                    if (pair.Value == null || !liveObject.TryGetPropertyValue(pair.Key, out var liveValue) || liveValue == null)
                        continue;

                    if (pair.Key == nameof(IControlModel.ID))
                        cloneObject[pair.Key] = liveValue.DeepClone();
                    else if (pair.Key == nameof(PrefabManagerModel.ManagerData))
                        pair.Value[nameof(IControlModel.ID)] = liveValue[nameof(IControlModel.ID)]?.DeepClone();
                    else
                        TakeIds(pair.Value, liveValue);
                }
            }
            else if (clone is JsonArray cloneArray && live is JsonArray liveArray)
            {
                for (var i = 0; i < Math.Min(cloneArray.Count, liveArray.Count); i++)
                    if (cloneArray[i] != null && liveArray[i] != null)
                        TakeIds(cloneArray[i]!, liveArray[i]!);
            }
        }

        // The ids of the controls inside the model are the values of the properties named ID.
        private static HashSet<string> OwnGuids(JsonNode node)
        {
            var own = new HashSet<string>();
            CollectOwnGuids(node, own);
            return own;
        }

        private static void CollectOwnGuids(JsonNode node, HashSet<string> own)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var pair in obj)
                    {
                        if (pair.Key == "ID" && pair.Value is JsonValue value && value.TryGetValue<string>(out var id) && Guid.TryParse(id, out _))
                            own.Add(id.ToLowerInvariant());
                        else if (pair.Value != null)
                            CollectOwnGuids(pair.Value, own);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array)
                        if (item != null)
                            CollectOwnGuids(item, own);
                    break;
            }
        }

        private static string ReplaceOwnGuids(string json)
        {
            var own = OwnGuids(JsonNode.Parse(json)!);
            var guidMap = new Dictionary<string, string>();
            return Regex.Replace(json, GuidPattern, match =>
            {
                var key = match.Value.ToLowerInvariant();
                if (!own.Contains(key))
                    return match.Value;

                if (!guidMap.TryGetValue(key, out var newGuid))
                {
                    newGuid = Guid.NewGuid().ToString();
                    guidMap[key] = newGuid;
                }
                return newGuid;
            });
        }
    }
}
