// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

public class MeasuredInputTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly FrameCounter counter = new() { Focusable = true };
    private readonly Window window;

    public MeasuredInputTests()
    {
        window = windows.Add(new Window { Content = counter, Width = 100, Height = 100 });
        window.Show();
        // The first frame makes the drawing, and the hit test reads it from the second one.
        TreeDragMouse.Render(window);
        TreeDragMouse.Render(window);
    }

    public void Dispose() => windows.Dispose();

    // Counts the frames that draw it. Each move of the pointer over it changes its look.
    private sealed class FrameCounter : Control
    {
        public int Frames { get; private set; }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Black, Bounds);
            context.Custom(new CountOperation(this, Bounds));
        }

        private sealed class CountOperation(FrameCounter owner, Rect bounds) : ICustomDrawOperation
        {
            public Rect Bounds => bounds;
            public bool HitTest(Point point) => true;
            public void Render(ImmediateDrawingContext context) => owner.Frames++;
            public bool Equals(ICustomDrawOperation? other) => false;
            public void Dispose() { }
        }
    }

    [AvaloniaFact]
    public void Move_OverAControl_ReachesItAndDrawsNoFrame()
    {
        var moves = 0;
        counter.PointerMoved += (_, _) => moves++;
        var before = counter.Frames;

        new MeasuredInput(window).Move(new Point(50, 50));
        TestServiceProviderFactory.Pump();

        Assert.Equal(1, moves);
        Assert.Equal(before, counter.Frames);
    }

    [AvaloniaFact]
    public void MiddleClick_OnAControl_PressesAndReleasesTheMiddleButton()
    {
        var buttons = new List<PointerUpdateKind>();
        counter.PointerPressed += (_, e) => buttons.Add(e.GetCurrentPoint(counter).Properties.PointerUpdateKind);
        counter.PointerReleased += (_, e) => buttons.Add(e.GetCurrentPoint(counter).Properties.PointerUpdateKind);

        new MeasuredInput(window).MiddleClick(new Point(50, 50));
        TestServiceProviderFactory.Pump();

        Assert.Equal([PointerUpdateKind.MiddleButtonPressed, PointerUpdateKind.MiddleButtonReleased], buttons);
    }

    // The reason for this class.
    [AvaloniaFact]
    public void MouseMove_OfTheHeadlessExtensions_DrawsAFrame()
    {
        var before = counter.Frames;

        window.MouseMove(new Point(50, 50));

        Assert.True(counter.Frames > before);
    }

    [AvaloniaFact]
    public void PressKey_OnTheFocusedControl_ReachesItAndDrawsNoFrame()
    {
        counter.Focus();
        TreeDragMouse.Render(window);
        var keys = new List<Key>();
        counter.KeyDown += (_, e) => keys.Add(e.Key);
        var before = counter.Frames;

        new MeasuredInput(window).PressKey(Key.Enter, PhysicalKey.Enter);
        TestServiceProviderFactory.Pump();

        Assert.Equal([Key.Enter], keys);
        Assert.Equal(before, counter.Frames);
    }
}
