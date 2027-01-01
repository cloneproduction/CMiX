// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Input;

namespace CMiX.UI.Controls.Collection;

// Tells when the body of a control can leave the window: it is far from the view, and the user does not use it.
// In use: the focus is in it, a button that was pressed in it is still down, or a popup of it is open.
internal sealed class BodyStay
{
    // The distance above and below the view that is near the view, as a part of the window height.
    private const double Near = 0.1;

    // A body leaves the window at this larger distance, so a small scroll does not take it out and in.
    private const double Far = 0.35;

    private readonly Control control;
    // Called when one of the uses ends.
    private readonly Action ended;
    private TopLevel? pressedWindow;
    private Popup? openPopup;

    public BodyStay(Control control, Action ended)
    {
        this.control = control;
        this.ended = ended;
        control.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        control.PropertyChanged += OnPropertyChanged;
    }

    // The view, in the coordinates of the control. Null when it is not known, and empty when the control is in a closed card.
    public Rect? Viewport { get; set; }

    public bool IsNearTheView => IsWithin(Near);

    public bool IsFarFromTheView => Viewport is not null && TopLevel.GetTopLevel(control) is not null && !IsWithin(Far);

    // A control with no height counts too.
    private bool IsWithin(double distance)
    {
        if (Viewport is not { Height: > 0 } view || TopLevel.GetTopLevel(control) is not { } window)
            return false;

        var margin = distance * window.Bounds.Height;
        return view.Bottom + margin >= 0 && view.Top - margin <= control.Bounds.Height;
    }

    public bool IsInUse() => control.IsKeyboardFocusWithin || pressedWindow is not null || HasAnOpenPopup();

    // The control leaves the window.
    public void Stop()
    {
        Viewport = null;
        StopPress();
        StopPopup();
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == InputElement.IsKeyboardFocusWithinProperty && !control.IsKeyboardFocusWithin)
            ended();
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        StopPress();
        pressedWindow = TopLevel.GetTopLevel(control);
        pressedWindow?.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        pressedWindow?.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e) => EndPress();

    // A window that lost the pointer gets no release: the next move has no button.
    private void OnMoved(object? sender, PointerEventArgs e)
    {
        var buttons = e.GetCurrentPoint(null).Properties;
        if (!buttons.IsLeftButtonPressed && !buttons.IsRightButtonPressed && !buttons.IsMiddleButtonPressed)
            EndPress();
    }

    private void EndPress()
    {
        StopPress();
        ended();
    }

    private void StopPress()
    {
        pressedWindow?.RemoveHandler(InputElement.PointerReleasedEvent, OnReleased);
        pressedWindow?.RemoveHandler(InputElement.PointerMovedEvent, OnMoved);
        pressedWindow = null;
    }

    private bool HasAnOpenPopup()
    {
        StopPopup();
        openPopup = PopupSessions.In(TopLevel.GetTopLevel(control))?.Open.FirstOrDefault(IsOfTheBody);
        if (openPopup is null)
            return false;

        openPopup.Closed += OnPopupClosed;
        return true;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        StopPopup();
        ended();
    }

    private void StopPopup()
    {
        if (openPopup is not null)
            openPopup.Closed -= OnPopupClosed;
        openPopup = null;
    }

    // Goes up from the popup, also through a popup that opened it.
    private bool IsOfTheBody(Popup popup)
    {
        StyledElement? part = popup;
        while (part is not null && part != control)
            part = OpenerOrParentOf(part);
        return part is not null;
    }

    private static StyledElement? OpenerOrParentOf(StyledElement part)
    {
        if (part is Popup { PlacementTarget: { } target })
            return target;

        return part.Parent ?? (part as Visual)?.GetVisualParent() as StyledElement;
    }
}
