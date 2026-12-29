// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Finds the first places where the projects of two Studios differ, for the text of an error.
internal static class ProjectDifference
{
    private const int Places = 3;

    public static string Of(Project first, Project second)
    {
        var places = new List<string>();
        Compare(NodeOf(first), NodeOf(second), "project", places);
        return string.Join("; ", places);
    }

    private static JsonNode? NodeOf(Project project) => JsonSerializer.SerializeToNode((ProjectModel)project.ToModel(), ProjectSerializer.Options);

    private static void Compare(JsonNode? first, JsonNode? second, string path, List<string> places)
    {
        if (places.Count == Places || JsonNode.DeepEquals(first, second))
            return;

        if (first is JsonObject firstObject && second is JsonObject secondObject)
        {
            foreach (var name in firstObject.Select(property => property.Key).Union(secondObject.Select(property => property.Key)).ToList())
                Compare(firstObject[name], secondObject[name], $"{path}.{name}", places);
            return;
        }

        if (first is JsonArray firstArray && second is JsonArray secondArray && firstArray.Count == secondArray.Count)
        {
            for (var i = 0; i < firstArray.Count; i++)
                Compare(firstArray[i], secondArray[i], $"{path}[{i}]", places);
            return;
        }

        places.Add($"{path}: {TextOf(first)} and {TextOf(second)}");
    }

    private static string TextOf(JsonNode? node)
    {
        if (node is JsonArray array)
            return $"{array.Count} items";

        var text = node?.ToJsonString() ?? "null";
        return text.Length > 60 ? text[..60] : text;
    }
}
