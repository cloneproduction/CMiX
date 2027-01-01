// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The guides of the preview in its View popup: the eye, the list of the guides and the options of the Grid and the Radial.
public partial class PanelPreviewGuides : UserControl
{
    public PanelPreviewGuides()
    {
        InitializeComponent();
        guideList.AddHandler(PointerPressedEvent, BlockOtherThanTogglePress, RoutingStrategies.Tunnel);
    }

    // In a list of Avalonia, a right press or a Shift press on an entry clears the other entries.
    private void BlockOtherThanTogglePress(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            e.Handled = true;
    }
}
