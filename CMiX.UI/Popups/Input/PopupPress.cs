// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Popups.Input;

// The press, the drag and the release of the pointer in one window and in its popups.
internal sealed class PopupPress
{
    // The popups that opened during the press, in the order that they opened.
    private readonly List<Popup> opened = [];
    private int? pointerId;
    private PixelPoint pressedAt;
    private double pressScaling = 1;
    private bool moved;
    private Control? lit;
    private bool raisingContextRequest;
    private bool raisingWheel;
    private bool contextRequestedOnPress;

    public bool IsRunning => pointerId is not null;

    public void AddOpened(Popup popup) => opened.Add(popup);

    public void RemoveClosed(Popup popup)
    {
        opened.Remove(popup);
        if (lit is not null && popup.Child is Visual child && (child == lit || child.IsVisualAncestorOf(lit)))
            Light(null);
    }

    public void OnPressed(TopLevel root, PointerPressedEventArgs e)
    {
        End();
        contextRequestedOnPress = false;

        // A press that OutsideClick took only closes popups.
        if (e.Handled)
            return;

        var properties = e.GetCurrentPoint(root).Properties;
        if (!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed)
            return;

        pointerId = e.Pointer.Id;
        pressedAt = ScreenOf.Pointer(e, root);
        pressScaling = root.RenderScaling;
    }

    // The controls have seen the press. A control that ended its mode on the right press took it, so no menu opens.
    public void OnPressedAfterControls(TopLevel root, PointerPressedEventArgs e)
    {
        if (pointerId != e.Pointer.Id || !e.GetCurrentPoint(root).Properties.IsRightButtonPressed || e.Source is not Control source)
            return;

        var pointer = e.Pointer;
        Dispatcher.UIThread.Post(() => RequestContext(source, pointer, e), DispatcherPriority.Send);
    }

    private void RequestContext(Control source, IPointer pointer, PointerPressedEventArgs press)
    {
        if (pointerId != pointer.Id || OutsideClick.Took(source, pointer))
            return;

        contextRequestedOnPress = true;
        raisingContextRequest = true;
        try
        {
            source.RaiseEvent(new ContextRequestedEventArgs(press));
        }
        finally
        {
            raisingContextRequest = false;
        }
    }

    // The release of a right press that opened the menu must not open it a second time.
    public void OnContextRequested(ContextRequestedEventArgs e)
    {
        if (raisingContextRequest || !contextRequestedOnPress)
            return;

        contextRequestedOnPress = false;
        e.Handled = true;
    }

    public void OnMoved(TopLevel root, PointerEventArgs e)
    {
        if (pointerId != e.Pointer.Id || opened.Count == 0)
            return;

        var screen = ScreenOf.Pointer(e, root);
        if (!moved && IsFarFromPress(screen))
            moved = true;

        if (moved)
            Light(EntryAt(screen));
    }

    // The press captures the pointer to the toggle, so the wheel over a popup is raised again on the control under it.
    public void OnWheel(TopLevel root, PointerWheelEventArgs e)
    {
        if (raisingWheel || pointerId != e.Pointer.Id || opened.Count == 0)
            return;

        var screen = ScreenOf.Pointer(e, root);
        if (HitAt(screen, out _) is not Interactive hit || TopLevel.GetTopLevel(hit) is not { } host)
            return;

        e.Handled = true;
        moved = true;

        raisingWheel = true;
        try
        {
            hit.RaiseEvent(new PointerWheelEventArgs(hit, e.Pointer, host, host.PointToClient(screen), e.Timestamp,
                e.Properties, e.KeyModifiers, e.Delta) { RoutedEvent = InputElement.PointerWheelChangedEvent });
        }
        finally
        {
            raisingWheel = false;
        }

        Dispatcher.UIThread.Post(() => Light(EntryAt(screen)), DispatcherPriority.Render);
    }

    public void OnReleased(TopLevel root, PointerReleasedEventArgs e)
    {
        if (pointerId != e.Pointer.Id)
            return;

        var entry = moved ? EntryAt(ScreenOf.Pointer(e, root)) : null;
        End();
        Dispatcher.UIThread.Post(() => contextRequestedOnPress = false);

        if (entry is null)
            return;

        e.Handled = true;
        PopupEntries.Pick(entry);
    }

    private void End()
    {
        Light(null);
        opened.Clear();
        pointerId = null;
        moved = false;
    }

    private bool IsFarFromPress(PixelPoint screen)
    {
        var dx = (screen.X - pressedAt.X) / pressScaling;
        var dy = (screen.Y - pressedAt.Y) / pressScaling;
        return Math.Sqrt(dx * dx + dy * dy) >= PopupPressDrag.PickDistance;
    }

    // The entry under the point in the popups that opened during the press, the last one first.
    private Control? EntryAt(PixelPoint screen)
    {
        if (HitAt(screen, out var content) is not { } hit)
            return null;

        return PopupEntries.EntryOf(hit, content!);
    }

    // The visual under the point in the popups that opened during the press, the last one first, and the content of its popup.
    private Visual? HitAt(PixelPoint screen, out Control? content)
    {
        for (var i = opened.Count - 1; i >= 0; i--)
        {
            if (opened[i].Child is not Control child || TopLevel.GetTopLevel(child) is not { } host)
                continue;

            if (host.InputHitTest(host.PointToClient(screen)) is not Visual hit || (hit != child && !child.IsVisualAncestorOf(hit)))
                continue;

            content = child;
            return hit;
        }

        content = null;
        return null;
    }

    private void Light(Control? entry)
    {
        if (ReferenceEquals(entry, lit))
            return;

        PopupEntries.Unlight(lit);
        lit = entry;
        PopupEntries.Light(entry);
    }
}
