// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Modes;

namespace CMiX.UI.Drag;

// One resize of a body by its grip. A release or a lost capture commits it. Escape or a right press gives back the height of the press.
internal sealed class ResizeDrag : IModeTemporary
{
    private readonly Control owner;
    private readonly Control grip;
    private readonly Control body;
    private readonly Func<double, double> snapHeight;
    private readonly Action? keep;
    private readonly IPointer pointer;
    private readonly Point startPoint;
    private readonly double startBoundsHeight;
    private readonly double startHeight;
    private PressEndsMode? pressEnds;
    private bool ended;

    private ResizeDrag(Control owner, Control grip, Control body, Func<double, double> snapHeight, Action? keep, IPointer pointer, Point startPoint)
    {
        this.owner = owner;
        this.grip = grip;
        this.body = body;
        this.snapHeight = snapHeight;
        this.keep = keep;
        this.pointer = pointer;
        this.startPoint = startPoint;
        startBoundsHeight = body.Bounds.Height;
        startHeight = body.Height;
    }

    // The owner holds the mode and gives the positions. The grip holds the pointer. The body is never lower than its MinHeight.
    public static void Start(Control owner, Control grip, Control body, Func<double, double> snapHeight, PointerPressedEventArgs e) =>
        Begin(owner, grip, body, snapHeight, null, e);

    // As Start. The action keep runs one time when the resize is committed. It does not run after a cancel.
    public static void StartAndKeep(Control owner, Control grip, Control body, Func<double, double> snapHeight, Action keep, PointerPressedEventArgs e) =>
        Begin(owner, grip, body, snapHeight, keep, e);

    private static void Begin(Control owner, Control grip, Control body, Func<double, double> snapHeight, Action? keep, PointerPressedEventArgs e)
    {
        e.Pointer.Capture(grip);
        var resize = new ResizeDrag(owner, grip, body, snapHeight, keep, e.Pointer, e.GetPosition(owner));
        resize.pressEnds = PressEndsMode.StartTakingClick(owner, resize);
        resize.Hook();
    }

    public bool IsInMode => !ended;

    public void CommitMode()
    {
        if (ended)
            return;

        End();
        keep?.Invoke();
    }

    public void CancelMode()
    {
        if (ended)
            return;

        body.Height = startHeight;
        End();
    }

    private void Hook()
    {
        grip.PointerMoved += OnMoved;
        grip.PointerCaptureLost += OnCaptureLost;
        grip.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel);
    }

    private void Unhook()
    {
        grip.PointerMoved -= OnMoved;
        grip.PointerCaptureLost -= OnCaptureLost;
        grip.RemoveHandler(InputElement.PointerReleasedEvent, OnReleased);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (ended)
            return;

        var height = e.GetPosition(owner).Y - startPoint.Y + startBoundsHeight;
        body.Height = Math.Max(snapHeight(height), body.MinHeight);
    }

    // The resize ends when the pointer is taken away without a release.
    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e) => CommitMode();

    private void OnReleased(object? sender, PointerReleasedEventArgs e) => CommitMode();

    private void End()
    {
        ended = true;
        Unhook();
        pressEnds?.Dispose();
        pressEnds = null;
        if (ReferenceEquals(pointer.Captured, grip))
            pointer.Capture(null);
    }
}
