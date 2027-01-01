// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Popups.Placement;

// Watches the child of a popup while the popup opens: it says when the layout changed, and when the user acts in the popup.
internal sealed class PopupOpenWatcher
{
    private readonly Action layoutChanged;
    private readonly Action userActed;
    private Control? watched;

    public PopupOpenWatcher(Action layoutChanged, Action userActed)
    {
        this.layoutChanged = layoutChanged;
        this.userActed = userActed;
    }

    public void Start(Control child)
    {
        Stop();
        watched = child;
        child.LayoutUpdated += OnLayoutUpdated;
        child.AddHandler(InputElement.PointerPressedEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        child.AddHandler(InputElement.PointerWheelChangedEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        child.AddHandler(InputElement.KeyDownEvent, OnUserInput, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public void Stop()
    {
        if (watched is null)
            return;

        watched.LayoutUpdated -= OnLayoutUpdated;
        watched.RemoveHandler(InputElement.PointerPressedEvent, OnUserInput);
        watched.RemoveHandler(InputElement.PointerWheelChangedEvent, OnUserInput);
        watched.RemoveHandler(InputElement.KeyDownEvent, OnUserInput);
        watched = null;
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => layoutChanged();

    private void OnUserInput(object? sender, RoutedEventArgs e) => userActed();
}
