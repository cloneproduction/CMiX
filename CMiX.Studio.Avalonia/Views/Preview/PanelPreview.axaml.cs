// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The panel that shows the image that the engine sends. Its DataContext is the PreviewReceiver.
// While the panel is in the visual tree, it ticks the receiver on each animation frame.
// The title bar shows the item of the Selection and its pin.
public partial class PanelPreview : UserControl
{
    public static readonly StyledProperty<PreviewSelection?> SelectionProperty =
        AvaloniaProperty.Register<PanelPreview, PreviewSelection?>(nameof(Selection));

    public PreviewSelection? Selection
    {
        get => GetValue(SelectionProperty);
        set => SetValue(SelectionProperty, value);
    }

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
        Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Stop();
        Start();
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

        var current = ++loop;
        top.RequestAnimationFrame(_ => OnFrame(current));
    }

    // Ends the frame loop: a frame of an older loop does nothing and asks for no next frame.
    private void Stop()
    {
        loop++;
        if (receiver == null)
            return;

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

    // Shows the surface of the receiver, fit into the image host with the aspect of the image, centered.
    private void Show(PreviewReceiver source)
    {
        if (visual == null)
            return;

        if (shownSurface != source.Surface)
        {
            shownSurface = source.Surface;
            visual.Surface = shownSurface;
        }

        var bounds = imageHost.Bounds.Size;
        if (source.ImageWidth == 0 || source.ImageHeight == 0)
        {
            visual.Size = default;
            return;
        }

        var scale = Math.Min(bounds.Width / source.ImageWidth, bounds.Height / source.ImageHeight);
        var size = new Vector(source.ImageWidth * scale, source.ImageHeight * scale);
        visual.Size = size;
        visual.Offset = new Vector3D((bounds.Width - size.X) / 2, (bounds.Height - size.Y) / 2, 0);
    }
}
