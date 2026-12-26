// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts;

// A text area of two lines with the grip of the list.
public class TextBoxResizableTests
{
    private sealed class Scene
    {
        public StringValue Model { get; } = new() { Value = "One" };
        public TextBoxResizable Area { get; }
        public Window Window { get; }
        public TextBox Inner { get; }
        public Border Grip { get; }
        public BorderPositioned Frame { get; }

        public Scene()
        {
            Area = new TextBoxResizable { DataContext = Model, VerticalAlignment = VerticalAlignment.Top };
            Area.Bind(TextBoxResizable.TextProperty, new Binding(nameof(StringValue.Value)));
            Window = TestWindow.ShowWithoutClips(Area, 400, 800);
            Inner = Support.Parts.Find<TextBox>(Area, "PART_TextBox");
            Grip = Support.Parts.Find<Border>(Area, "resizeBorder");
            Frame = Support.Parts.Find<BorderPositioned>(Area, "frame");
        }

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

    private static double TwoLines => Tokens.Get<double>("TextAreaHeight2");

    private static double GripHeight => Tokens.Get<double>("IconSize");

    [AvaloniaFact]
    public void Show_AtTheStart_IsTwoLinesAndTheGripInOneFrame()
    {
        var scene = new Scene();

        Assert.Equal(TwoLines, scene.Inner.Bounds.Height);
        Assert.Equal(GripHeight, scene.Grip.Bounds.Height);
        Assert.Equal(TwoLines + GripHeight, scene.Area.Bounds.Height);
        Assert.Equal(scene.Area.Bounds.Size, scene.Frame.Bounds.Size);
        Assert.Equal(TwoLines, scene.Grip.TranslatePoint(new Point(0, 0), scene.Area)!.Value.Y);
    }

    [AvaloniaFact]
    public void Show_ManyLines_StaysTwoLinesHigh()
    {
        var scene = new Scene();

        scene.Model.Value = "1\n2\n3\n4\n5\n6";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(TwoLines, scene.Inner.Bounds.Height);
    }

    [AvaloniaFact]
    public void Drag_Down_MakesTheAreaAndItsTextBoxTaller()
    {
        var scene = new Scene();

        scene.Release(scene.Drag(50));

        Assert.Equal(TwoLines + 50, scene.Inner.Bounds.Height);
        Assert.Equal(TwoLines + 50 + GripHeight, scene.Area.Bounds.Height);
    }

    [AvaloniaFact]
    public void Drag_FarUp_StopsAtTwoLines()
    {
        var scene = new Scene();
        scene.Release(scene.Drag(50));

        scene.Release(scene.Drag(-200));

        Assert.Equal(TwoLines, scene.Inner.Bounds.Height);
    }

    [AvaloniaFact]
    public void Escape_DuringADrag_GivesBackTheHeightAndTheNextDragWorks()
    {
        var scene = new Scene();

        var end = scene.Drag(50);
        Assert.Equal(TwoLines + 50, scene.Inner.Bounds.Height);
        scene.PressEscape();
        scene.Release(end);
        Assert.Equal(TwoLines, scene.Inner.Bounds.Height);

        scene.Release(scene.Drag(30));

        Assert.Equal(TwoLines + 30, scene.Inner.Bounds.Height);
    }

    [AvaloniaFact]
    public void Text_TypedOrSetInTheModel_GoesBothWays()
    {
        var scene = new Scene();
        Assert.Equal("One", scene.Inner.Text);

        scene.Inner.Focus();
        scene.Window.KeyTextInput("Two");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Two", scene.Model.Value);

        scene.Model.Value = "Three";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Three", scene.Inner.Text);
    }

    [AvaloniaFact]
    public void Press_BesideTheText_FocusesTheTextBoxAndDarkensTheFrame()
    {
        var scene = new Scene();
        TestWindow.Render();
        Assert.Equal(Tokens.Color("SurfaceInputBrush"), ((ISolidColorBrush)scene.Frame.Background!).Color);

        var corner = scene.Inner.TranslatePoint(new Point(scene.Inner.Bounds.Width - 2, scene.Inner.Bounds.Height - 2), scene.Window)!.Value;
        PointerInput.Click(scene.Window, corner);

        Assert.True(scene.Inner.IsFocused);
        Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), ((ISolidColorBrush)scene.Frame.Background!).Color);
    }

    [AvaloniaFact]
    public void Show_InAStitchedColumn_GivesItsPlaceToTheFrame()
    {
        var area = new TextBoxResizable();
        TestWindow.Show(new StackPanelPositioned { Children = { area, new Button() } });

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(Support.Parts.Find<BorderPositioned>(area, "frame")));
    }
}
