// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Persistence;

// Fingerprints a Project's current state so two processes can check they hold the same
// project without transmitting the whole thing.
// The preview item is not in the fingerprint: a selection in the tree does not change the project.
public static class ProjectStateHash
{
    public static string Compute(Project project)
    {
        return Compute((ProjectModel)project.ToModel());
    }

    public static string Compute(ProjectModel model)
    {
        var json = JsonSerializer.Serialize(model with { PreviewItem = new() }, ProjectSerializer.Options);
        return HashOf(json);
    }

    // The fingerprint of what the user saves. The selected item of each list is not in it: a click in the tree is no change to save.
    // The sync keeps Compute: the selection of a list travels to the engine.
    public static string ComputeWithoutSelection(Project project)
    {
        return ComputeWithoutSelection((ProjectModel)project.ToModel());
    }

    public static string ComputeWithoutSelection(ProjectModel model)
    {
        var root = JsonSerializer.SerializeToNode(model with { PreviewItem = new() }, ProjectSerializer.Options);
        RemoveSelection(root);
        return HashOf(root.ToJsonString());
    }

    private static void RemoveSelection(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            obj.Remove(nameof(ManagerDataModel.SelectedIndex));
            foreach (var property in obj)
                if (property.Value is not null)
                    RemoveSelection(property.Value);
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array)
                if (child is not null)
                    RemoveSelection(child);
        }
    }

    private static string HashOf(string json)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }
}
