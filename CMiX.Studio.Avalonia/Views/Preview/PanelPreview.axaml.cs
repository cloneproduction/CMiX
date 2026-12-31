// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Rendering.Composition;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The panel that shows the image that the engine sends. Its DataContext is the PreviewReceiver.
// While the panel is in the visual tree, it ticks the receiver on each animation frame.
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

    // One step of the wheel or of a zoom key.
    internal const double ZoomStep = 1.15;

    private PreviewZoom? listenedZoom;
    private PreviewPan? pan;
    private ShortcutMap? listenedShortcuts;
    private PreviewReceiver? receiver;
    private TopLevel? top;
    private CompositionSurfaceVisual? visual;
    private CompositionSurface? shownSurface;
    private int loop;

    public PanelPreview()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ListenToZoom();
        ListenToShortcuts();
        Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        StopListeningToZoom();
        StopListeningToShortcuts();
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
        Stop();
        Start();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.Y != 0)
            listenedZoom?.ZoomAt(e.GetPosition(imageHost), Math.Pow(ZoomStep, e.Delta.Y));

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
    }

    private void OnZoomChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PreviewZoom.ImageRect))
            PlaceImage();
    }

    private void ListenToShortcuts()
    {
        listenedShortcuts = WindowContext.Of(this)?.Shortcuts;
        if (listenedShortcuts == null)
            return;

        listenedShortcuts.PropertyChanged += OnShortcutsChanged;
        KeyHintSource.SetHints(this, PreviewKeyHints.For(listenedShortcuts));
    }

    private void StopListeningToShortcuts()
    {
        if (listenedShortcuts != null)
            listenedShortcuts.PropertyChanged -= OnShortcutsChanged;

        listenedShortcuts = null;
    }

    private void OnShortcutsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShortcutMap.Gestures) && listenedShortcuts != null)
            KeyHintSource.SetHints(this, PreviewKeyHints.For(listenedShortcuts));
    }

    // Attaches to the receiver and starts the frame loop. Does nothing when the panel is not in a window.
    private void Start()
    {
        if (DataContext is not PreviewReceiver next)
            return;

        var root = TopLevel.GetTopLevel(this);
        if (root == null)
            return;

        var compositor = ElementComposition.GetElementVisual(this)?.Compositor;
        if (compositor == null)
            return;

        receiver = next;
        top = root;
        receiver.Attach(compositor);
        visual = compositor.CreateSurfaceVisual();
        ElementComposition.SetElementChildVisual(imageHost, visual);
        PlaceImage();

        var current = ++loop;
        top.RequestAnimationFrame(_ => OnFrame(current));
    }

    // Ends the frame loop: a frame of an older loop does nothing and asks for no next frame.
    private void Stop()
    {
        loop++;
        if (receiver == null)
            return;

        UpdateZoom(default);
        ElementComposition.SetElementChildVisual(imageHost, null);
        visual = null;
        shownSurface = null;
        receiver.Detach();
        receiver = null;
        top = null;
    }

    private async void OnFrame(int current)
    {
        var ticked = receiver;
        if (current != loop || ticked == null)
            return;

        await ticked.Tick();

        if (current != loop || top == null)
            return;

        Show(ticked);
        top.RequestAnimationFrame(_ => OnFrame(current));
    }

    // Shows the surface of the receiver at the place that the zoom gives.
    private void Show(PreviewReceiver source)
    {
        if (visual == null)
            return;

        if (shownSurface != source.Surface)
        {
            shownSurface = source.Surface;
            visual.Surface = shownSurface;
        }

        UpdateZoom(new PixelSize(source.ImageWidth, source.ImageHeight));
    }

    private void UpdateZoom(PixelSize image)
    {
        if (top != null)
            listenedZoom?.Update(imageHost.Bounds.Size, image, top.RenderScaling);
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

        if (visual == null)
            return;

        visual.Size = new Vector(place.Width, place.Height);
        visual.Offset = new Vector3D(place.X, place.Y, 0);
    }
}
