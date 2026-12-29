// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Drag;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Drag;

// The part resizes a body that is not a list.
public class ResizeDragTests
{
    private const double StartHeight = 100;
    private const double LeastHeight = 40;

    private sealed class Scene
    {
        public Border Body { get; } = new() { Height = StartHeight, MinHeight = LeastHeight, Background = Brushes.Gray };
        public Border Grip { get; } = new() { Height = 16, Background = Brushes.Gray };
        public StackPanel Owner { get; }
        public Window Window { get; }
        public List<double> KeptHeights { get; } = [];

        public Scene()
            : this(height => height)
        {
        }

        public Scene(Func<double, double> snapHeight)
            : this((scene, e) => ResizeDrag.Start(scene.Owner, scene.Grip, scene.Body, snapHeight, e))
        {
        }

        private Scene(Action<Scene, PointerPressedEventArgs> start)
        {
            Owner = new StackPanel
            {
                Children = { Body, Grip },
                ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Reset" } } },
            };
            Grip.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (e.GetCurrentPoint(Owner).Properties.IsLeftButtonPressed)
                    start(this, e);
            }, RoutingStrategies.Tunnel);
            Window = TestWindow.ShowWithoutClips(Owner, 400, 800);
        }

        // A scene that writes the height of each resize that is kept.
        public static Scene ThatKeeps() =>
            new((scene, e) => ResizeDrag.StartAndKeep(scene.Owner, scene.Grip, scene.Body, height => height,
                () => scene.KeptHeights.Add(scene.Body.Height), e));

        // Presses the grip and moves the pointer by dy. Gives the last point.
        public Point Drag(double dy)
        {
            TestWindow.Render();
            var start = PointerInput.CenterOf(Window, Grip);
            var end = start + new Point(0, dy);
            PointerInput.Move(Window, start);
            Window.MouseDown(start, MouseButton.Left);
            Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            return end;
        }

        public void PressEscape()
        {
            Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }

        public void Release(Point at)
        {
            Window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void Drag_Down_MakesTheBodyTaller()
    {
        var scene = new Scene();

        scene.Drag(50);

        Assert.Equal(StartHeight + 50, scene.Body.Height);
    }

    [AvaloniaFact]
    public void Drag_FarUp_StopsAtTheMinHeight()
    {
        var scene = new Scene();

        scene.Drag(-StartHeight);

        Assert.Equal(LeastHeight, scene.Body.Height);
    }

    [AvaloniaFact]
    public void Drag_WithASnap_UsesTheSnappedHeight()
    {
        var scene = new Scene(height => Math.Round(height / 20) * 20);

        scene.Drag(33);

        Assert.Equal(140, scene.Body.Height);
    }

    [AvaloniaFact]
    public void Release_AfterADrag_KeepsTheHeight()
    {
        var scene = new Scene();

        var end = scene.Drag(50);
        scene.Release(end);
        PointerInput.Move(scene.Window, end + new Point(0, 5));

        Assert.Equal(StartHeight + 50, scene.Body.Height);
    }

    [AvaloniaFact]
    public void Escape_DuringADrag_GivesBackTheHeight()
    {
        var scene = new Scene();

        scene.Drag(50);
        Assert.Equal(StartHeight + 50, scene.Body.Height);
        scene.PressEscape();

        Assert.Equal(StartHeight, scene.Body.Height);
    }

    [AvaloniaFact]
    public void Drag_AfterAnEscape_ChangesTheHeightAgain()
    {
        var scene = new Scene();

        var end = scene.Drag(50);
        scene.PressEscape();
        scene.Release(end);
        Assert.Equal(StartHeight, scene.Body.Height);

        end = scene.Drag(30);
        scene.Release(end);

        Assert.Equal(StartHeight + 30, scene.Body.Height);
    }

    // The left button is held, or the platform reports the right button alone.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.LeftMouseButton)]
    [InlineData(RawInputModifiers.None)]
    public void RightPress_DuringADrag_GivesBackTheHeightAndOpensNoMenu(RawInputModifiers held)
    {
        var scene = new Scene();
        var at = new Point(20, 20);

        scene.Drag(50);
        Assert.Equal(StartHeight + 50, scene.Body.Height);
        scene.Window.MouseDown(at, MouseButton.Right, held);
        scene.Window.MouseUp(at, MouseButton.Right, held);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(StartHeight, scene.Body.Height);
        Assert.False(scene.Owner.ContextMenu!.IsOpen);

        // With no drag, the same press opens the menu.
        scene.Release(at);
        TestWindow.Render();
        PointerInput.Click(scene.Window, at, MouseButton.Right);
        Assert.True(scene.Owner.ContextMenu.IsOpen);
    }

    [AvaloniaFact]
    public void CaptureLost_DuringADrag_KeepsTheHeight()
    {
        var scene = new Scene();
        var pointer = PointerInput.WatchPressedPointer(scene.Grip);

        var end = scene.Drag(50);
        Assert.Same(scene.Grip, pointer()!.Captured);
        pointer()!.Capture(null);
        Dispatcher.UIThread.RunJobs();
        PointerInput.Move(scene.Grip, PointerInput.NewPointer(), end + new Point(0, 40), scene.Window);
        scene.PressEscape();

        Assert.Equal(StartHeight + 50, scene.Body.Height);
    }

    [AvaloniaFact]
    public void StartAndKeep_TwoReleases_RunsTheActionOneTimeForEach()
    {
        var scene = Scene.ThatKeeps();

        var end = scene.Drag(50);
        Assert.Empty(scene.KeptHeights);
        scene.Release(end);
        Assert.Equal([StartHeight + 50], scene.KeptHeights);

        end = scene.Drag(30);
        scene.Release(end);
        Assert.Equal([StartHeight + 50, StartHeight + 80], scene.KeptHeights);
    }

    [AvaloniaFact]
    public void StartAndKeep_ALostCapture_RunsTheActionOneTime()
    {
        var scene = Scene.ThatKeeps();
        var pointer = PointerInput.WatchPressedPointer(scene.Grip);

        var end = scene.Drag(50);
        pointer()!.Capture(null);
        Dispatcher.UIThread.RunJobs();
        scene.Release(end);

        Assert.Equal([StartHeight + 50], scene.KeptHeights);
    }

    [AvaloniaFact]
    public void StartAndKeep_TwoEscapes_NeverRunsTheAction()
    {
        var scene = Scene.ThatKeeps();

        for (var time = 0; time < 2; time++)
        {
            var end = scene.Drag(50);
            scene.PressEscape();
            scene.Release(end);
            Assert.Equal(StartHeight, scene.Body.Height);
        }

        Assert.Empty(scene.KeptHeights);
    }

    [AvaloniaFact]
    public void StartAndKeep_ARightPress_NeverRunsTheAction()
    {
        var scene = Scene.ThatKeeps();
        var at = new Point(20, 20);

        scene.Drag(50);
        scene.Window.MouseDown(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        scene.Window.MouseUp(at, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        scene.Release(at);

        Assert.Equal(StartHeight, scene.Body.Height);
        Assert.Empty(scene.KeptHeights);
    }
}
