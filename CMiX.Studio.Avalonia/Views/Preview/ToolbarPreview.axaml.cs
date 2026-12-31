// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The bar of the Preview panel: the sources, the name of the item, the pin and the zoom. Its data context is the PanelSide.
public partial class ToolbarPreview : UserControl
{
    public ToolbarPreview()
    {
        InitializeComponent();
    }

    private void OnPreviewToggleClick(object? sender, RoutedEventArgs e) => (DataContext as PanelSide)?.ShowPreview();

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
