// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The bar of the Preview panel: the sources, the name of the item, the pin, the zoom and the View popup with the channels and the guides. Its data context is the PreviewArea of the panel.
public partial class ToolbarPreview : UserControl
{
    public ToolbarPreview()
    {
        InitializeComponent();
        guideList.AddHandler(PointerPressedEvent, BlockOtherThanTogglePress, RoutingStrategies.Tunnel);
    }

    public bool IsViewOpen => viewToggle.IsChecked == true;

    public void OpenView() => viewToggle.Open();

    public void CloseView() => viewToggle.IsChecked = false;

    // In a list of Avalonia, a right press or a Shift press on an entry clears the other entries.
    private void BlockOtherThanTogglePress(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            e.Handled = true;
    }
}
