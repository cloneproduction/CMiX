// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Two models with the same pins and Blend give the same fingerprint, whatever their IDs, name, modulators and selection.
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
                root.Remove(nameof(ITextureFilterModel.ModulatorManager));
            }
            RemoveState(node);
            if (model is ITextureFilterModel filter)
                RemoveSelectorItems(node, filter.TextureSelectors().Select(selector => selector.ID).ToHashSet());

            return Guids.Replace(node.ToJsonString(), string.Empty);
        }

        // A preset never changes the textures of a filter, so the items of its texture selectors are not part of it.
        private static void RemoveSelectorItems(JsonNode node, HashSet<Guid> selectorIds)
        {
            if (node is JsonObject obj)
            {
                if (IsSelector(obj, selectorIds) && obj[nameof(PrefabManagerModel.ManagerData)] is JsonObject managerData)
                    managerData.Remove(nameof(ManagerDataModel.Items));
                foreach (var property in obj)
                    if (property.Value != null) RemoveSelectorItems(property.Value, selectorIds);
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    if (child != null) RemoveSelectorItems(child, selectorIds);
            }
        }

        private static bool IsSelector(JsonObject obj, HashSet<Guid> selectorIds) =>
            obj[nameof(PrefabManagerModel.ID)] is JsonValue id && id.TryGetValue<Guid>(out var guid) && selectorIds.Contains(guid);

        // The selected index of a list is state, not data: a new model has 0, an empty live list has -1.
        // A preset never changes the modulator assignment of a value, so it is not part of it.
        private static void RemoveState(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                obj.Remove("SelectedIndex");
                obj.Remove(nameof(ModulatableValueModel<float>.ModulatorID));
                obj.Remove(nameof(ModulatableValueModel<float>.BoundOutputName));
                foreach (var property in obj)
                    if (property.Value != null) RemoveState(property.Value);
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    if (child != null) RemoveState(child);
            }
        }
    }
}
