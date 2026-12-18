// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CMiX.Core.Factories;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;

namespace CMiX.Core.Presets
{
    // Two models with the same pins and Blend are the same, whatever their IDs, name, modulators and selection.
    // The selector of the Studio compares a filter to its preset to show the asterisk.
    public static class PresetComparer
    {
        private static readonly Regex Guids = new(ControlCloner.GuidPattern, RegexOptions.Compiled);

        public static bool AreSame(IControlModel first, IControlModel second)
        {
            return TextOf(first) == TextOf(second);
        }

        private static string TextOf(IControlModel model)
        {
            var root = JsonSerializer.SerializeToNode(model, typeof(IControlModel), ProjectSerializer.Options)!.AsObject();
            root.Remove(nameof(ItemModel.Name));
            root.Remove(nameof(ItemModel.Hidden));
            root.Remove(nameof(ItemModel.Solo));
            root.Remove(nameof(TextureShaderModel.PresetName));
            root.Remove(nameof(TextureShaderModel.ModulatorManager));
            RemoveState(root);

            return Guids.Replace(root.ToJsonString(), string.Empty);
        }

        // The selected index of a list is state, not data: a new model has 0, an empty live list has -1.
        // A preset never changes the modulator assignment of a value or the textures of a filter, so they are not part of it.
        private static void RemoveState(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                obj.Remove("SelectedIndex");
                obj.Remove(nameof(ManagerDataModel.Items));
                foreach (var key in ControlCloner.KeptFromLive)
                    obj.Remove(key);
                foreach (var property in obj)
                    if (property.Value is not null)
                        RemoveState(property.Value);
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    if (child is not null)
                        RemoveState(child);
            }
        }
    }
}
