// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Views.Shell.Windows;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The panel that shows the image that the engine sends. Its DataContext is the PreviewReceiver.
// While the panel is in the visual tree, its PreviewFrameLoop runs.
public partial class PanelPreview : UserControl
{
    public static readonly StyledProperty<PreviewGuides?> GuidesProperty =
        AvaloniaProperty.Register<PanelPreview, PreviewGuides?>(nameof(Guides));

    public static readonly StyledProperty<PreviewZoom?> ZoomProperty =
        AvaloniaProperty.Register<PanelPreview, PreviewZoom?>(nameof(Zoom));

    // The guides of the area that shows the view. Null shows no guide.
    public PreviewGuides? Guides
    {
        get => GetValue(GuidesProperty);
        set => SetValue(GuidesProperty, value);
    }

    // The zoom of the area that shows the view. Each area keeps its own. Null shows no image.
    public PreviewZoom? Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    private readonly PreviewFrameLoop frames;
    private PreviewZoom? listenedZoom;
    private PreviewPan? pan;
    private PreviewKeyHints? keyHints;

    public PanelPreview()
    {
        InitializeComponent();
        frames = new PreviewFrameLoop(this, imageHost);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ListenToZoom();
        ShowKeyHints();
        StartFrames();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        frames.Stop();
        StopListeningToZoom();
        keyHints?.Dispose();
        keyHints = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ZoomProperty && this.IsAttachedToVisualTree())
            ListenToZoom();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        frames.Stop();
        StartFrames();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.Y != 0)
            listenedZoom?.ZoomAt(e.GetPosition(imageHost), Math.Pow(PreviewZoom.Step, e.Delta.Y));

        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (listenedZoom is not { Scale: > 0 } zoom || !e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
            return;

        pan?.CommitMode();
        pan = PreviewPan.Start(imageHost, zoom, e);
    }

    private void ListenToZoom()
    {
        StopListeningToZoom();
        listenedZoom = Zoom;
        frames.Zoom = listenedZoom;
        if (listenedZoom != null)
            listenedZoom.PropertyChanged += OnZoomChanged;

        PlaceImage();
    }

    private void StopListeningToZoom()
    {
        pan?.CommitMode();
        pan = null;
        if (listenedZoom != null)
            listenedZoom.PropertyChanged -= OnZoomChanged;

        listenedZoom = null;
        frames.Zoom = null;
    }

    private void OnZoomChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PreviewZoom.ImageRect))
            PlaceImage();
    }

    // A window with no context gives no hints.
    private void ShowKeyHints()
    {
        if (WindowContext.Of(this)?.Shortcuts is { } shortcuts)
            keyHints = new PreviewKeyHints(this, shortcuts);
    }

    private void StartFrames()
    {
        if (DataContext is PreviewReceiver receiver)
            frames.Start(receiver);
    }

    // Gives the image and the checkerboard behind it the place of the zoom.
    private void PlaceImage()
    {
        var place = listenedZoom?.ImageRect ?? default;

        checkerboard.IsVisible = place != default;
        checkerboard.Width = place.Width;
        checkerboard.Height = place.Height;
        Canvas.SetLeft(checkerboard, place.X);
        Canvas.SetTop(checkerboard, place.Y);

        frames.Place(place);
    }
}
