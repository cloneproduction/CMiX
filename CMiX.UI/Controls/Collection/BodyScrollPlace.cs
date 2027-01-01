// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// Keeps a part of the view in its place on the screen while a card comes or a place gets another height: the scroll moves by the distance that the part moves in the content.
// When the content is too short for this scroll, it gets a MinHeight until the cards near the view are in.
internal sealed class BodyScrollPlace
{
    // The place that waits for the end of the running layout pass, on the ScrollViewer.
    private static readonly AttachedProperty<BodyScrollPlace?> PendingProperty =
        AvaloniaProperty.RegisterAttached<BodyScrollPlace, ScrollViewer, BodyScrollPlace?>("Pending");

    private readonly ScrollViewer scroller;
    private readonly Control content;
    private readonly Visual part;
    private readonly double offset;
    private readonly double top;
    private IDisposable? heldHeight;

    private BodyScrollPlace(ScrollViewer scroller, Control content, Visual part)
    {
        this.scroller = scroller;
        this.content = content;
        this.part = part;
        offset = scroller.Offset.Y;
        top = TopInContent() ?? 0;
    }

    // Null when there is nothing to keep: no ScrollViewer, the scroll at the top, or no part in view.
    public static BodyScrollPlace? Around(Control control)
    {
        if (control.FindAncestorOfType<ScrollViewer>() is not { Offset.Y: > 0, IsEffectivelyVisible: true } scroller)
            return null;

        if (scroller.Presenter?.Child is not { } content || PartInView(content, content.Bounds.Y, scroller.Viewport.Height) is not { } found)
            return null;

        return new BodyScrollPlace(scroller, content, found.Visual);
    }

    // The scroll follows at the end of the next or the running layout pass, before the frame. One place serves every change of the pass.
    public static void KeepInThisLayout(Control control)
    {
        if (control.FindAncestorOfType<ScrollViewer>() is not { } scroller || scroller.GetValue(PendingProperty) is not null)
            return;

        if (Around(control) is not { } place)
            return;

        scroller.SetValue(PendingProperty, place);
        scroller.LayoutUpdated += place.OnLayoutUpdated;
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        scroller.LayoutUpdated -= OnLayoutUpdated;
        scroller.ClearValue(PendingProperty);
        Restore();
        // The new offset can show more kept bodies.
        scroller.UpdateLayout();
    }

    // The layout is done before the call.
    public void Restore()
    {
        if (TopInContent() is not { } now)
            return;

        var wanted = offset + now - top;
        HoldHeightFor(wanted);
        scroller.Offset = scroller.Offset.WithY(wanted);
    }

    private double? TopInContent() => part.TranslatePoint(default, content)?.Y;

    private void HoldHeightFor(double wantedOffset)
    {
        var missing = wantedOffset + scroller.Viewport.Height - scroller.Extent.Height;
        var height = content.Bounds.Height + missing;
        if (missing <= 0 || height <= content.MinHeight)
            return;

        // This priority leaves a MinHeight that another part sets as it is.
        heldHeight = content.SetValue(Layoutable.MinHeightProperty, height, BindingPriority.Animation);
        content.DetachedFromVisualTree += OnContentDetached;
        // ApplicationIdle is below the priority of the cards.
        Dispatcher.UIThread.Post(ReleaseHeight, DispatcherPriority.ApplicationIdle);
        content.UpdateLayout();
    }

    private void OnContentDetached(object? sender, VisualTreeAttachmentEventArgs e) => ReleaseHeight();

    private void ReleaseHeight()
    {
        content.DetachedFromVisualTree -= OnContentDetached;
        heldHeight?.Dispose();
        heldHeight = null;
    }

    private readonly record struct Part(Visual Visual, double Top);

    // The highest part with its top in view, else the innermost part that spans the view. It goes only into the parts that span the top of the view.
    private static Part? PartInView(Visual visual, double top, double height)
    {
        if (!visual.IsVisible || top >= height || top + visual.Bounds.Height <= 0)
            return null;

        var best = new Part(visual, top);
        if (top >= 0)
            return best;

        foreach (var child in visual.GetVisualChildren())
            if (PartInView(child, top + child.Bounds.Y, height) is { } found && IsBetter(found, best))
                best = found;

        return best;
    }

    private static bool IsBetter(Part found, Part best)
    {
        if (found.Top >= 0)
            return best.Top < 0 || found.Top < best.Top;

        return best.Top < 0;
    }
}
