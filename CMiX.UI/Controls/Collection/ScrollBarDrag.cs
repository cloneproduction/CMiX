// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Controls.Collection;

// Tells when the user drags the bar of a ScrollViewer fast. A new card waits for the end of it: the view leaves a place before its card is made.
// The wheel, the keys and a scroll by code are never fast.
internal sealed class ScrollBarDrag
{
    private const double FastViewsPerSecond = 3;
    private static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan ShortestTime = TimeSpan.FromMilliseconds(4);

    // In view heights. A move of the pointer to the side also moves the view a little.
    private const double SmallestMove = 0.05;

    private static readonly AttachedProperty<ScrollBarDrag?> InstanceProperty =
        AvaloniaProperty.RegisterAttached<ScrollBarDrag, ScrollViewer, ScrollBarDrag?>("Instance");

    private readonly ScrollViewer? scroller;
    private readonly DispatcherTimer rest;
    private double top;
    private long movedAt;

    private ScrollBarDrag(ScrollViewer? scroller)
    {
        this.scroller = scroller;
        rest = new DispatcherTimer(Rest, DispatcherPriority.Background, OnRest);
        rest.Stop();
        scroller?.AddHandler(Thumb.DragStartedEvent, OnDragStarted, handledEventsToo: true);
        scroller?.AddHandler(Thumb.DragDeltaEvent, OnDragDelta, handledEventsToo: true);
        scroller?.AddHandler(Thumb.DragCompletedEvent, OnDragCompleted, handledEventsToo: true);
    }

    public bool IsFast { get; private set; }

    // Raised when the drag is not fast any more.
    public event Action? Slowed;

    // With no ScrollViewer around it, a control never waits.
    public static ScrollBarDrag Around(Control control)
    {
        if (control.FindAncestorOfType<ScrollViewer>() is not { } found)
            return new ScrollBarDrag(null);

        return found.GetOrMake(InstanceProperty, scroller => new ScrollBarDrag(scroller));
    }

    private void OnDragStarted(object? sender, VectorEventArgs e)
    {
        top = scroller!.Offset.Y;
        movedAt = Stopwatch.GetTimestamp();
    }

    // A slider in a card has a thumb too.
    private void OnDragDelta(object? sender, VectorEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ScrollBar>() is { } bar && bar.TemplatedParent == scroller)
            ReadMove();
    }

    // Also comes when the bar leaves the window during a drag.
    private void OnDragCompleted(object? sender, VectorEventArgs e) => Slow();

    // Small moves add up until they are long enough to give a speed.
    private void ReadMove()
    {
        if (scroller!.Viewport.Height <= 0)
            return;

        var now = Stopwatch.GetTimestamp();
        var time = Stopwatch.GetElapsedTime(movedAt, now);
        var move = Math.Abs(scroller.Offset.Y - top) / scroller.Viewport.Height;
        if (time < ShortestTime || move < SmallestMove)
            return;

        var speed = move / time.TotalSeconds;
        (top, movedAt) = (scroller.Offset.Y, now);
        rest.Stop();
        if (speed <= FastViewsPerSecond)
        {
            Slow();
            return;
        }

        IsFast = true;
        rest.Start();
    }

    private void OnRest(object? sender, EventArgs e) => Slow();

    private void Slow()
    {
        rest.Stop();
        if (!IsFast)
            return;

        IsFast = false;
        Slowed?.Invoke();
    }
}
