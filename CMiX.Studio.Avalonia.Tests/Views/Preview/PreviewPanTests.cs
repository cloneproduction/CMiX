// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// An image of 200 x 100 in a panel of 400 x 300. In Fit it is at 0, 50 with a size of 400 x 200.
public sealed class PreviewPanTests : IDisposable
{
    private const uint FormatUnorm = 28;
    private const double OnePixel = 1;

    private static readonly Point Start = new(120, 130);
    private static readonly Point AroundTheImage = new(120, 20);
    private static readonly Vector Distance = new(30, -20);

    private readonly TestWindows windows = new();
    private readonly FakePreviewImage image = new() { ReadInteropResult = false };
    private readonly PreviewReceiver receiver;
    private readonly IDisposable sender;
    private readonly PreviewViewSettings settings = new();
    private readonly PanelPreview panel;
    private readonly Window window;

    public PreviewPanTests()
    {
        var time = new FakeTimeProvider();
        var senderName = Guid.NewGuid().ToString();
        receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        sender = SpoutTestMap.Create(senderName, FormatUnorm);
        panel = new PanelPreview { DataContext = receiver, ViewSettings = settings };
        window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
    }

    private PreviewZoom Zoom => settings.Zoom;

    private Panel ImageHost => panel.FindControl<Panel>("imageHost")!;

    public void Dispose()
    {
        windows.Dispose();
        sender.Dispose();
        receiver.Dispose();
    }

    private void ShowImage()
    {
        window.Show();
        image.Import(1, 200, 100);
        AnimationFrames.RunUntil(() => Zoom.Scale > 0);
        Assert.Equal(new Rect(0, 50, 400, 200), Zoom.ImageRect);
    }

    private void Press(Point at) => Press(at, RawInputModifiers.None);

    private void Press(Point at, RawInputModifiers keys)
    {
        window.MouseMove(at, keys);
        window.MouseDown(at, MouseButton.Middle, keys);
        Dispatcher.UIThread.RunJobs();
    }

    private void MoveTo(Point to) => MoveTo(to, RawInputModifiers.MiddleMouseButton);

    private void MoveTo(Point to, RawInputModifiers held)
    {
        window.MouseMove(to, held);
        Dispatcher.UIThread.RunJobs();
    }

    private void Release(Point at)
    {
        window.MouseUp(at, MouseButton.Middle);
        Dispatcher.UIThread.RunJobs();
    }

    private void Turn(Point at, Vector delta)
    {
        window.MouseWheel(at, delta);
        Dispatcher.UIThread.RunJobs();
    }

    private void PressRight(Point at)
    {
        window.MouseDown(at, MouseButton.Right, RawInputModifiers.MiddleMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    private void PressEscape()
    {
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private Point PartAt(Point point)
    {
        var rect = Zoom.ImageRect;
        return new Point((point.X - rect.X) / rect.Width, (point.Y - rect.Y) / rect.Height);
    }

    private void AssertSamePart(Point expected, Point point)
    {
        var part = PartAt(point);
        Assert.Equal(expected.X, part.X, OnePixel / Zoom.ImageRect.Width);
        Assert.Equal(expected.Y, part.Y, OnePixel / Zoom.ImageRect.Height);
    }

    // The drag of before no longer moves the image, and the cursor of before is back.
    private void AssertEnded()
    {
        var after = Zoom.ImageRect;
        MoveTo(Start + new Vector(-50, 40));
        Assert.Equal(after, Zoom.ImageRect);
        Assert.Null(ImageHost.Cursor);
    }

    [AvaloniaFact]
    public void Wheel_OverTheImage_KeepsThePartUnderThePointer()
    {
        ShowImage();
        var part = PartAt(Start);

        Turn(Start, new Vector(0, 1));
        Assert.Equal(2 * 1.15, Zoom.Scale, 1e-9);
        AssertSamePart(part, Start);

        Turn(Start, new Vector(0, 0.5));
        Assert.Equal(2 * Math.Pow(1.15, 1.5), Zoom.Scale, 1e-9);
        AssertSamePart(part, Start);

        Turn(Start, new Vector(0, -1.5));
        Assert.Equal(2, Zoom.Scale, 1e-9);
        AssertSamePart(part, Start);
    }

    [AvaloniaFact]
    public void Wheel_AroundTheImage_ZoomsAndIsHandled()
    {
        ShowImage();
        var left = 0;
        window.PointerWheelChanged += (_, _) => left++;

        Turn(AroundTheImage, new Vector(0, 1));

        Assert.Equal(2 * 1.15, Zoom.Scale, 1e-9);
        Assert.Equal(0, left);
    }

    [AvaloniaFact]
    public void Wheel_ToTheSide_KeepsFit()
    {
        ShowImage();

        Turn(Start, new Vector(1, 0));

        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
    }

    [AvaloniaFact]
    public void Drag_WithTheMiddleButton_MovesTheImageByItsDistance()
    {
        ShowImage();
        foreach (var start in new[] { Start, AroundTheImage })
        {
            var before = Zoom.ImageRect;
            Press(start);
            Assert.Equal(StandardCursorType.Hand.ToString(), ImageHost.Cursor?.ToString());
            MoveTo(start + Distance / 2);
            MoveTo(start + Distance);
            Release(start + Distance);

            Assert.Equal(before.Translate(Distance), Zoom.ImageRect);
            AssertEnded();
        }

        Assert.Equal(PreviewZoomMode.Free, Zoom.Mode);
    }

    [AvaloniaFact]
    public void Drag_FromALineOfAGuide_MovesTheImage()
    {
        ShowImage();
        settings.Guides.Shown.Add(PreviewGuide.Center);
        var middle = Zoom.ImageRect.Center;

        Press(middle);
        MoveTo(middle + Distance);
        Release(middle + Distance);

        Assert.Equal(new Rect(0, 50, 400, 200).Translate(Distance), Zoom.ImageRect);
        AssertEnded();
    }

    [AvaloniaFact]
    public void Drag_OutOfThePanel_StillMovesTheImage()
    {
        ShowImage();
        Press(new Point(390, 130));
        MoveTo(new Point(450, 130));

        Assert.Equal(new Rect(60, 50, 400, 200), Zoom.ImageRect);
    }

    [AvaloniaFact]
    public void Drag_WithCtrl_ZoomsAtThePointOfThePress()
    {
        ShowImage();
        var part = PartAt(Start);

        Press(Start, RawInputModifiers.Control);
        MoveTo(Start + new Vector(25, -40), RawInputModifiers.MiddleMouseButton | RawInputModifiers.Control);
        Assert.Equal(2 * Math.Exp(0.2), Zoom.Scale, 1e-9);
        AssertSamePart(part, Start);

        MoveTo(Start + new Vector(25, 40), RawInputModifiers.MiddleMouseButton | RawInputModifiers.Control);
        Assert.Equal(2 * Math.Exp(-0.2), Zoom.Scale, 1e-9);
        AssertSamePart(part, Start);

        Release(Start + new Vector(25, 40));
        AssertEnded();
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Press_WithNoMove_KeepsFit(RawInputModifiers keys)
    {
        ShowImage();

        Press(Start, keys);
        MoveTo(Start, RawInputModifiers.MiddleMouseButton | keys);
        Release(Start);

        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
        AssertEnded();
    }

    [AvaloniaTheory]
    [InlineData(MouseButton.Left)]
    [InlineData(MouseButton.Right)]
    public void Drag_WithAnotherButton_ChangesNothing(MouseButton button)
    {
        ShowImage();
        var reached = 0;
        window.AddHandler(InputElement.PointerPressedEvent, (_, _) => reached++, RoutingStrategies.Bubble);

        window.MouseMove(Start);
        window.MouseDown(Start, button);
        MoveTo(Start + Distance, button == MouseButton.Left ? RawInputModifiers.LeftMouseButton : RawInputModifiers.RightMouseButton);
        window.MouseUp(Start + Distance, button);

        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
        Assert.Equal(1, reached);
    }

    [AvaloniaFact]
    public void CaptureLost_TwoTimes_KeepsTheView()
    {
        ShowImage();
        IPointer? pointer = null;
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) => pointer = e.Pointer, RoutingStrategies.Tunnel);
        for (var time = 0; time < 2; time++)
        {
            var before = Zoom.ImageRect;
            Press(Start);
            MoveTo(Start + Distance);
            pointer!.Capture(null);

            Assert.Equal(before.Translate(Distance), Zoom.ImageRect);
            AssertEnded();
            Release(Start);
        }
    }

    [AvaloniaFact]
    public void Release_WhileAnotherButtonIsHeld_EndsTheDrag()
    {
        ShowImage();
        Press(Start);
        MoveTo(Start + Distance);
        window.MouseDown(Start + Distance, MouseButton.Left, RawInputModifiers.MiddleMouseButton);
        window.MouseUp(Start + Distance, MouseButton.Middle, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        AssertEnded();
        Assert.Equal(new Rect(0, 50, 400, 200).Translate(Distance), Zoom.ImageRect);
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void Cancel_TwoTimes_PutsTheViewOfThePressBack(bool isEscape, bool startsFree)
    {
        ShowImage();
        var menus = 0;
        window.AddHandler(Control.ContextRequestedEvent, (_, _) => menus++, RoutingStrategies.Tunnel);
        if (startsFree)
            Zoom.ZoomAt(new Point(90, 120), 1.234567);
        var before = Zoom.ImageRect;
        var scale = Zoom.Scale;
        var mode = Zoom.Mode;

        for (var time = 0; time < 2; time++)
        {
            Press(Start);
            MoveTo(Start + Distance);
            Turn(Start + Distance, new Vector(0, 1));
            Assert.NotEqual(before, Zoom.ImageRect);

            if (isEscape)
                PressEscape();
            else
                PressRight(Start + Distance);

            Assert.Equal(before, Zoom.ImageRect);
            Assert.Equal(scale, Zoom.Scale);
            Assert.Equal(mode, Zoom.Mode);
            AssertEnded();

            if (!isEscape)
                window.MouseUp(Start, MouseButton.Right, RawInputModifiers.MiddleMouseButton);
            Release(Start);
        }

        Assert.Equal(0, menus);
    }

    [AvaloniaFact]
    public void Remove_ThePanelTwoTimes_EndsTheDragAndKeepsTheView()
    {
        ShowImage();
        for (var time = 0; time < 2; time++)
        {
            Press(Start);
            MoveTo(Start + Distance);
            var scale = Zoom.Scale;

            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(ImageHost.Cursor);
            Release(Start);

            window.Content = panel;
            image.Import(1, 200, 100);
            AnimationFrames.RunUntil(() => Zoom.Scale > 0);
            Assert.Equal(new Rect(0, 50, 400, 200).Translate(Distance * (time + 1)), Zoom.ImageRect);
            Assert.Equal(scale, Zoom.Scale);
            AssertEnded();
        }
    }

    [AvaloniaFact]
    public void ViewSettings_ReplacedDuringADrag_EndsTheDrag()
    {
        ShowImage();
        Press(Start);
        MoveTo(Start + Distance);

        var next = new PreviewViewSettings();
        panel.ViewSettings = next;
        AnimationFrames.RunUntil(() => next.Zoom.Scale > 0);

        AssertEnded();
        Assert.Equal(PreviewZoomMode.Fit, next.Zoom.Mode);
    }

    [AvaloniaFact]
    public void WheelAndDrag_WithNoImage_ChangeNothing()
    {
        panel.DataContext = null;
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Turn(Start, new Vector(0, 1));
        Press(Start);
        MoveTo(Start + Distance);
        Release(Start + Distance);

        Assert.Equal(PreviewZoomMode.Fit, Zoom.Mode);
        Assert.Equal(default, Zoom.ImageRect);
        Assert.Null(ImageHost.Cursor);
    }
}
