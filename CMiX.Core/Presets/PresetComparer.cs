// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Presets
{
    // Two models with the same pins and Blend are the same, whatever their IDs, name, modulators and selection.
    // The selector of the Studio compares a filter to its preset to show the modified dot.
    public static class PresetComparer
    {
        private static readonly Regex Guids = new(ControlCloner.GuidPattern, RegexOptions.Compiled);

        public static bool AreSame(IControlModel first, IControlModel second)
        {
            return TextOf(first) == TextOf(second);
        }

        private static string TextOf(IControlModel model)
        {
            var node = JsonSerializer.SerializeToNode(model, typeof(IControlModel), ProjectSerializer.Options)!;
            if (node is JsonObject root)
            {
                root.Remove(nameof(ItemModel.Name));
                root.Remove(nameof(ItemModel.Hidden));
                root.Remove(nameof(ItemModel.Solo));
                root.Remove("PresetName");
                root.Remove(nameof(TextureFilterModel.ModulatorManager));
            }
            RemoveState(node);

            return Guids.Replace(node.ToJsonString(), string.Empty);
        }

        // The selected index of a list is state, not data: a new model has 0, an empty live list has -1.
        // A preset never changes the modulator assignment of a value or the textures of a filter, so they are not part of it.
        private static void RemoveState(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                obj.Remove("SelectedIndex");
                obj.Remove(nameof(ManagerDataModel.Items));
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
