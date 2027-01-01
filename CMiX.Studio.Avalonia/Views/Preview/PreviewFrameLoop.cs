// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Views.Preview;

// Ticks the receiver on each animation frame of the window of the panel, and shows its surface in the host.
// A hidden panel makes no tick, and the loop goes on.
public sealed class PreviewFrameLoop
{
    private readonly Control panel;
    private readonly Control host;

    private PreviewReceiver? receiver;
    private TopLevel? top;
    private CompositionSurfaceVisual? visual;
    private CompositionSurface? shownSurface;
    private int loop;

    public PreviewFrameLoop(Control panel, Control host)
    {
        this.panel = panel;
        this.host = host;
    }

    // Gets the size of the image on each frame, and no image on Stop.
    public PreviewZoom? Zoom { get; set; }

    // Attaches to the receiver and starts the frame loop. Does nothing when the panel is not in a window.
    public void Start(PreviewReceiver next)
    {
        var root = TopLevel.GetTopLevel(panel);
        if (root == null)
            return;

        var compositor = ElementComposition.GetElementVisual(panel)?.Compositor;
        if (compositor == null)
            return;

        receiver = next;
        top = root;
        receiver.Attach(compositor);
        visual = compositor.CreateSurfaceVisual();
        ElementComposition.SetElementChildVisual(host, visual);
        Place(Zoom?.ImageRect ?? default);

        var current = ++loop;
        top.RequestAnimationFrame(_ => OnFrame(current));
    }

    // Ends the frame loop: a frame of an older loop does nothing and asks for no next frame.
    public void Stop()
    {
        loop++;
        if (receiver == null)
            return;

        UpdateZoom(default);
        ElementComposition.SetElementChildVisual(host, null);
        visual = null;
        shownSurface = null;
        receiver.Detach();
        receiver = null;
        top = null;
    }

    // Puts the image at a place in the host. Does nothing while the loop does not run.
    public void Place(Rect place)
    {
        if (visual == null)
            return;

        visual.Size = new Vector(place.Width, place.Height);
        visual.Offset = new Vector3D(place.X, place.Y, 0);
    }

    private async void OnFrame(int current)
    {
        var ticked = receiver;
        if (current != loop || ticked == null)
            return;

        if (panel.IsEffectivelyVisible)
            await ticked.Tick();

        if (current != loop || top == null)
            return;

        Show(ticked);
        top.RequestAnimationFrame(_ => OnFrame(current));
    }

    // Shows the surface of the receiver and gives the size of its image to the zoom.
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
            Zoom?.Update(host.Bounds.Size, image, top.RenderScaling);
    }
}
