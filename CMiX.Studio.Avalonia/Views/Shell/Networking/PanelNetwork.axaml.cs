// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Shell.Networking;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The facts of the network, the primary engine and the list of the other engines.
public partial class PanelNetwork : UserControl
{
    // The engines whose order this list holds. The data context can be gone when the list leaves the window.
    private EngineList? heldEngines;

    public PanelNetwork()
    {
        InitializeComponent();
        // The list handles its keys, so this handler comes before it.
        engineList.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnListPointerEntered(object? sender, PointerEventArgs e)
    {
        ReleaseOrder();
        heldEngines = (DataContext as NetworkStatus)?.Engines;
        heldEngines?.HoldOrder();
    }

    private void OnListPointerExited(object? sender, PointerEventArgs e) => ReleaseOrder();

    // A new order gives the selection to another line and leaves the keyboard in the old one. A key starts from the selected line.
    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        var line = engineList.ContainerFromIndex(engineList.SelectedIndex);
        if (line is { IsKeyboardFocusWithin: false })
            line.Focus();
    }

    private void OnListDetached(object? sender, VisualTreeAttachmentEventArgs e) => ReleaseOrder();

    private void ReleaseOrder()
    {
        heldEngines?.ReleaseOrder();
        heldEngines = null;
    }
}
