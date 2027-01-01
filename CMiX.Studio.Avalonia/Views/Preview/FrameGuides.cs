// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;

namespace CMiX.Studio.Avalonia.Views.Preview;

// Draws the guides of a Preview panel over its image. Each guide is a light line on a wider dark line, so it shows on every image.
public class FrameGuides : Control
{
    private const double DarkWidth = 3;

    private static readonly IImmutableBrush DarkBrush = new ImmutableSolidColorBrush(Color.FromRgb(0, 0, 0), 0.3);
    private static readonly IImmutableBrush LightBrush = new ImmutableSolidColorBrush(Color.FromRgb(255, 255, 255), 0.6);

    public static readonly StyledProperty<PreviewGuides?> GuidesProperty =
        AvaloniaProperty.Register<FrameGuides, PreviewGuides?>(nameof(Guides));

    public static readonly StyledProperty<PreviewZoom?> ZoomProperty =
        AvaloniaProperty.Register<FrameGuides, PreviewZoom?>(nameof(Zoom));

    private PreviewGuides? listenedGuides;
    private PreviewZoom? listenedZoom;
    private TopLevel? top;

    static FrameGuides()
    {
        AffectsRender<FrameGuides>(GuidesProperty, ZoomProperty);
    }

    // Null draws nothing.
    public PreviewGuides? Guides
    {
        get => GetValue(GuidesProperty);
        set => SetValue(GuidesProperty, value);
    }

    // Null draws nothing.
    public PreviewZoom? Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Guides is not { IsHidden: false } guides || Zoom is not { } zoom || zoom.ImageRect == default)
            return;

        var scaling = top?.RenderScaling ?? 1;
        var lightPixels = PreviewGuideGeometry.LightPixels(scaling);
        var dark = new ImmutablePen(DarkBrush, DarkWidth);
        var light = new ImmutablePen(LightBrush, lightPixels / scaling);

        using var clip = context.PushClip(zoom.ImageRect);
        foreach (var guide in Enum.GetValues<PreviewGuide>().Where(guides.Shown.Contains))
        {
            var geometry = PreviewGuideGeometry.Create(LinesOf(guide, guides, zoom.Image), zoom, scaling);
            context.DrawGeometry(null, dark, geometry);
            // Skia draws a line of one pixel piece by piece, and then two lines that cross are lighter there. A fill is not.
            context.DrawGeometry(LightBrush, null, geometry.GetWidenedGeometry(light));
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        top = TopLevel.GetTopLevel(this);
        if (top != null)
            top.ScalingChanged += OnScalingChanged;

        ListenToGuides();
        ListenToZoom();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopListeningToGuides();
        StopListeningToZoom();
        if (top != null)
            top.ScalingChanged -= OnScalingChanged;

        top = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (!this.IsAttachedToVisualTree())
            return;

        if (change.Property == GuidesProperty)
            ListenToGuides();
        else if (change.Property == ZoomProperty)
            ListenToZoom();
    }

    private void ListenToGuides()
    {
        StopListeningToGuides();
        listenedGuides = Guides;
        if (listenedGuides != null)
            listenedGuides.PropertyChanged += OnGuidesChanged;
    }

    private void StopListeningToGuides()
    {
        if (listenedGuides != null)
            listenedGuides.PropertyChanged -= OnGuidesChanged;

        listenedGuides = null;
    }

    private void ListenToZoom()
    {
        StopListeningToZoom();
        listenedZoom = Zoom;
        if (listenedZoom != null)
            listenedZoom.PropertyChanged += OnZoomChanged;
    }

    private void StopListeningToZoom()
    {
        if (listenedZoom != null)
            listenedZoom.PropertyChanged -= OnZoomChanged;

        listenedZoom = null;
    }

    private void OnGuidesChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    private void OnZoomChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PreviewZoom.ImageRect) or nameof(PreviewZoom.Image))
            InvalidateVisual();
    }

    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateVisual();

    private static PreviewGuideLines LinesOf(PreviewGuide guide, PreviewGuides guides, PixelSize image)
    {
        return guide switch
        {
            PreviewGuide.Center => PreviewGuideLines.CreateCenter(image),
            PreviewGuide.Thirds => PreviewGuideLines.CreateThirds(image),
            PreviewGuide.GoldenRatio => PreviewGuideLines.CreateGoldenRatio(image),
            PreviewGuide.InnerSquares => PreviewGuideLines.CreateInnerSquares(image),
            PreviewGuide.Diagonals => PreviewGuideLines.CreateDiagonals(image),
            PreviewGuide.DynamicSymmetry => PreviewGuideLines.CreateDynamicSymmetry(image),
            PreviewGuide.Grid => PreviewGuideLines.CreateGrid(image, guides.GridCells, guides.GridGap),
            PreviewGuide.Radial => PreviewGuideLines.CreateRadial(image, guides.RadialParts),
            _ => throw new ArgumentOutOfRangeException(nameof(guide), guide, null)
        };
    }
}
