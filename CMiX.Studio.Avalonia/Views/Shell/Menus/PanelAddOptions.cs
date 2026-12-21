// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// The options of one open of the Add panel. No title gives no title row.
// ShowsSearch: false gives no search field, as the Add menu in the header of the Blender 3D view.
public sealed record PanelAddOptions(string? Title)
{
    public bool ShowsSearch { get; init; } = true;
}
