// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Preview;
using CMiX.UI.Modes;

namespace CMiX.Studio.Avalonia.Views.Preview;

// One middle drag over the image: it moves the image, or zooms at the point of the press when Ctrl is held at the press.
// A release or a lost capture keeps the view. Escape or a right press gives back the view of the press.
internal sealed class PreviewPan : IModeTemporary
{
    // The distance of a zoom drag that makes the image e times larger, as in the mockup.
    private const double ZoomDistance = 200;

    private readonly Control owner;
    private readonly PreviewZoom zoom;
    private readonly Action<Vector> applyMove;
    private readonly Action restoreView;
    private readonly IPointer pointer;
    private readonly Point start;
    private Point last;
    private IDisposable? cursor;
    private PressEndsMode? pressEnds;

    private PreviewPan(Control owner, PreviewZoom zoom, PointerPressedEventArgs e)
    {
        this.owner = owner;
        this.zoom = zoom;
        pointer = e.Pointer;
        start = e.GetPosition(owner);
        last = start;
        restoreView = zoom.KeepView();
        applyMove = e.KeyModifiers.HasFlag(KeyModifiers.Control) ? ZoomBy : zoom.PanBy;
    }

    public bool IsInMode { get; private set; }

    // The owner fills the place of the image and holds the pointer.
    public static PreviewPan Start(Control owner, PreviewZoom zoom, PointerPressedEventArgs e)
    {
        var pan = new PreviewPan(owner, zoom, e);
        pan.Begin();
        return pan;
    }

    public void CommitMode()
    {
        if (!IsInMode)
            return;

        IsInMode = false;
        owner.PointerMoved -= OnMoved;
        owner.PointerReleased -= OnReleased;
        owner.PointerCaptureLost -= OnCaptureLost;
        pressEnds?.Dispose();
        cursor?.Dispose();
        if (ReferenceEquals(pointer.Captured, owner))
            pointer.Capture(null);
    }

    public void CancelMode()
    {
        if (!IsInMode)
            return;

        CommitMode();
        restoreView();
    }

    private void Begin()
    {
        IsInMode = true;
        pointer.Capture(owner);
        cursor = owner.SetValue(InputElement.CursorProperty, new Cursor(StandardCursorType.Hand), BindingPriority.Animation);
        pressEnds = PressEndsMode.StartTakingClick(owner, this);
        owner.PointerMoved += OnMoved;
        owner.PointerReleased += OnReleased;
        owner.PointerCaptureLost += OnCaptureLost;
    }

    // Avalonia raises the release of the middle button as a move while another button is held.
    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (!e.GetCurrentPoint(owner).Properties.IsMiddleButtonPressed)
        {
            CommitMode();
            return;
        }

        var position = e.GetPosition(owner);
        var distance = position - last;
        last = position;
        if (distance != default)
            applyMove(distance);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e) => CommitMode();

    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e) => CommitMode();

    // Up is in, down is out.
    private void ZoomBy(Vector distance)
    {
        if (distance.Y != 0)
            zoom.ZoomAt(start, Math.Exp(-distance.Y / ZoomDistance));
    }
}
