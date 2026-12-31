// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The bar of the Preview panel: the sources, the name of the item, the pin, the zoom and the View popup with the channels and the guides. Its data context is the PanelSide.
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

    private void OnPreviewToggleClick(object? sender, RoutedEventArgs e) => (DataContext as PanelSide)?.ShowPreview();

    // In a list of Avalonia, a right press or a Shift press on an entry clears the other entries.
    private void BlockOtherThanTogglePress(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            e.Handled = true;
    }

    private void OnFitToggleClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PanelSide panel)
            return;

        var zoom = panel.PreviewViewSettings.Zoom;
        zoom.Fit();
        // The click turned the toggle on. With no image the mode did not change.
        fitToggle.SetCurrentValue(ToggleButton.IsCheckedProperty, zoom.Mode == PreviewZoomMode.Fit);
    }
}
