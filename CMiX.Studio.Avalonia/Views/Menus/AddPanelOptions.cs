// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The options of one open of the Add panel at a place. No title gives no title row.
    // ShowsTip: the card has a tip that points at the anchor (see PopupTip.Shows).
    // PassThrough: the control that keeps the pointer while the panel is open, as the menu that opens the panel.
    // ShowsSearch: false gives no search field, as the Add menu in the header of the Blender 3D view.
    public sealed record AddPanelOptions(string? Title)
    {
        public bool ShowsTip { get; init; }

        public IInputElement? PassThrough { get; init; }

        public bool ShowsSearch { get; init; } = true;
    }
}
