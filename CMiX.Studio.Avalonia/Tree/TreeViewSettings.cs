// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Text.Json;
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
    private bool showsOnTheWallOnly;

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
}
