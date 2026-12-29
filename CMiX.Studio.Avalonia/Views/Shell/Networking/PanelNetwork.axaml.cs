// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.UI.Wheel;

namespace CMiX.Studio.Avalonia.Views.Shell.Networking;

// The facts of the network, the primary engine and the list of the other engines.
public partial class PanelNetwork : UserControl
{
    // The engines whose order this list holds. The data context can be gone when the list leaves the window.
    private EngineList? heldEngines;

    // The engines whose SeekRequested this panel listens to.
    private EngineList? watchedEngines;

    public PanelNetwork()
    {
        InitializeComponent();
        // The list handles its keys, so this handler comes before it.
        engineList.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
        engineList.PropertyChanged += OnListPropertyChanged;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        WatchEngines();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopWatchingEngines();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (this.IsAttachedToVisualTree())
            WatchEngines();
    }

    private void WatchEngines()
    {
        StopWatchingEngines();
        watchedEngines = (DataContext as NetworkStatus)?.Engines;
        if (watchedEngines is not null)
            watchedEngines.SeekRequested += OnSeekRequested;
    }

    private void StopWatchingEngines()
    {
        if (watchedEngines is not null)
            watchedEngines.SeekRequested -= OnSeekRequested;

        watchedEngines = null;
    }

    private void OnSeekRequested(object? sender, EventArgs e)
    {
        if (watchedEngines is { IsPrimarySelected: true })
            primaryEntry.BringIntoView();
        else
            ShowLine(engineList.SelectedIndex);
    }

    // The list builds only the visible lines, so it scrolls to the place of the line first, and then the panel around it.
    // ListBox.ScrollIntoView leaves a dead line in the list when the area shows only a part of the list.
    private Control? ShowLine(int index)
    {
        if (index < 0 || engineList.Scroll is not ScrollViewer scroll)
            return null;

        var height = ScrollStep.GetItemHeight(scroll);
        var top = index * (height + ScrollStep.GetItemSpacing(scroll));
        var offset = Math.Clamp(scroll.Offset.Y, top + height - scroll.Viewport.Height, top);
        scroll.Offset = new Vector(0, offset);
        scroll.BringIntoView(new Rect(0, top - offset, scroll.Bounds.Width, height));
        UpdateLayout();
        return engineList.ContainerFromIndex(index);
    }

    private void OnListPointerEntered(object? sender, PointerEventArgs e)
    {
        ReleaseOrder();
        heldEngines = (DataContext as NetworkStatus)?.Engines;
        heldEngines?.HoldOrder();
    }

    private void OnListPointerExited(object? sender, PointerEventArgs e) => ReleaseOrder();

    // The keys start from the selected line. A new order gives the selection to another line and leaves the keyboard in the old one.
    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        var last = engineList.ItemCount - 1;
        var index = e.Key switch
        {
            Key.Up => Math.Max(engineList.SelectedIndex - 1, 0),
            Key.Down => Math.Min(engineList.SelectedIndex + 1, last),
            Key.Home => 0,
            Key.End => last,
            _ => -1
        };
        if (index < 0 || last < 0)
            return;

        engineList.SelectedIndex = index;
        ShowLine(index)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    // The list takes a line out of view away, but not its active line. A new order makes another line active,
    // so the line with the keyboard becomes active again. Else a scroll takes the keyboard out of the list.
    private void OnListPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != KeyboardNavigation.TabOnceActiveElementProperty)
            return;

        var line = engineList.GetRealizedContainers().FirstOrDefault(line => line.IsKeyboardFocusWithin);
        if (line is not null && line != e.NewValue)
            KeyboardNavigation.SetTabOnceActiveElement(engineList, line);
    }

    private void OnListDetached(object? sender, VisualTreeAttachmentEventArgs e) => ReleaseOrder();

    private void ReleaseOrder()
    {
        heldEngines?.ReleaseOrder();
        heldEngines = null;
    }
}
