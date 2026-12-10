// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Modulation;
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
        public static IControlModel CloneWithNewGuids(IControlModel model) => CloneSharing(model, Array.Empty<Guid>());

        // Makes a copy with new ids. The kept ids stay, so the copy shares these controls with the original.
        public static IControlModel CloneSharing(IControlModel model, IEnumerable<Guid> kept) =>
            ModelOf(JsonWithNewGuids(model, kept), model.GetType());

        // Makes a copy with new ids, then gives each control the id and the assignment at the same place in the live model.
        // The items of a list keep their new ids.
        public static IControlModel CloneForLive(IControlModel model, IControlModel live)
        {
            var clone = JsonNode.Parse(JsonWithNewGuids(model, Array.Empty<Guid>()))!;
            TakeFromLive(clone, JsonSerializer.SerializeToNode(live, live.GetType(), ProjectSerializer.Options));

            return ModelOf(clone.ToJsonString(), model.GetType());
        }

        private static string JsonWithNewGuids(IControlModel model, IEnumerable<Guid> kept) =>
            ReplaceOwnGuids(JsonSerializer.Serialize(model, model.GetType(), ProjectSerializer.Options), kept.ToHashSet());

        private static IControlModel ModelOf(string json, Type type) =>
            (IControlModel)JsonSerializer.Deserialize(json, type, ProjectSerializer.Options)
                ?? throw new InvalidOperationException($"Failed to clone {type.Name}: deserialization returned null.");

        // The id of a control, and the two values of a modulator assignment.
        private static readonly string[] KeptFromLive =
        {
            nameof(IControlModel.ID),
            nameof(ModulatableValueModel<float>.ModulatorID),
            nameof(ModulatableValueModel<float>.BoundOutputName),
        };

        private static void TakeFromLive(JsonNode clone, JsonNode live)
        {
            if (clone is JsonObject cloneObject && live is JsonObject liveObject)
            {
                foreach (var pair in cloneObject.ToList())
                {
                    if (pair.Value == null || !liveObject.TryGetPropertyValue(pair.Key, out var liveValue) || liveValue == null)
                        continue;

                    if (KeptFromLive.Contains(pair.Key))
                        cloneObject[pair.Key] = liveValue.DeepClone();
                    else if (pair.Key == nameof(PrefabManagerModel.ManagerData))
                        pair.Value[nameof(IControlModel.ID)] = liveValue[nameof(IControlModel.ID)]?.DeepClone();
                    else
                        TakeFromLive(pair.Value, liveValue);
                }
            }
            else if (clone is JsonArray cloneArray && live is JsonArray liveArray)
            {
                for (var i = 0; i < Math.Min(cloneArray.Count, liveArray.Count); i++)
                    if (cloneArray[i] != null && liveArray[i] != null)
                        TakeFromLive(cloneArray[i]!, liveArray[i]!);
            }
        }

        // The ids of the controls inside the model are the values of the properties named ID.
        private static HashSet<string> OwnGuids(JsonNode node, HashSet<Guid> kept)
        {
            var own = new HashSet<string>();
            CollectOwnGuids(node, kept, own);
            return own;
        }

        private static void CollectOwnGuids(JsonNode node, HashSet<Guid> kept, HashSet<string> own)
        {
            switch (node)
            {
                case JsonObject obj:
                    // A kept control is not part of the copy: its id and the ids inside it stay.
                    if (IsKept(obj, kept))
                        return;

                    foreach (var pair in obj)
                    {
                        if (pair.Key == nameof(IControlModel.ID) && TryReadGuid(pair.Value, out var id))
                            own.Add(id.ToString());
                        else if (pair.Value != null)
                            CollectOwnGuids(pair.Value, kept, own);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array)
                        if (item != null)
                            CollectOwnGuids(item, kept, own);
                    break;
            }
        }

        private static bool IsKept(JsonObject obj, HashSet<Guid> kept) =>
            TryReadGuid(obj[nameof(IControlModel.ID)], out var id) && kept.Contains(id);

        private static bool TryReadGuid(JsonNode node, out Guid id)
        {
            id = Guid.Empty;
            return node is JsonValue value && value.TryGetValue<string>(out var text) && Guid.TryParse(text, out id);
        }

        private static string ReplaceOwnGuids(string json, HashSet<Guid> kept)
        {
            var own = OwnGuids(JsonNode.Parse(json)!, kept);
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
