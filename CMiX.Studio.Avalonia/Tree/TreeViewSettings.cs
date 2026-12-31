// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

// The toggles of the filter popover of one tree area, saved as the PanelSettings of the area. Groups, scenes and textures always show.
public sealed partial class TreeViewSettings : ObservableObject
{
    [ObservableProperty]
    private bool showsFilters = true;

    [ObservableProperty]
    private bool showsEntities = true;

    [ObservableProperty]
    private bool showsCameras = true;

    [ObservableProperty]
    private bool showsLights = true;

    [ObservableProperty]
    private bool showsModifiers;

    // Only the rows that the engine draws: no hidden row and no row that a solo mutes.
    [ObservableProperty]
    private bool showsVisibleOnly;

    // No text, or a text that does not parse, gives the defaults.
    public static TreeViewSettings Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new TreeViewSettings();

        try
        {
            return JsonSerializer.Deserialize<TreeViewSettings>(text) ?? new TreeViewSettings();
        }
        catch (Exception)
        {
            return new TreeViewSettings();
        }
    }

    public string Write() => JsonSerializer.Serialize(this);

    // Replaces only the keys of the toggles and keeps the other keys of the text.
    public string WriteInto(string? text)
    {
        var root = ObjectOf(text);
        foreach (var (key, value) in ObjectOf(Write()))
            root[key] = value?.DeepClone();

        return root.ToJsonString();
    }

    // A text that is not a JSON object gives an empty object. The count reads the keys, and two equal keys throw there.
    private static JsonObject ObjectOf(string? text)
    {
        try
        {
            return JsonNode.Parse(text ?? "") is JsonObject { Count: > 0 } root ? root : [];
        }
        catch (Exception)
        {
            return [];
        }
    }
}
