// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Number;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorRamp;

using Parts = CMiX.UI.Tests.Support.Parts;

// The gradient editor: the handles follow the stops, the bar and the buttons add and remove stops,
// and the fields and the color button show and write the active stop.
public class EditorRampTests
{
    private sealed record Shown(Window Window, EditorRamp Editor);

    private static Shown Show() => Show(RampEdit.Default());

    // The window has room around the editor, so the mouse reaches the handles at both ends.
    private static Shown Show(RampEdit ramp)
    {
        var editor = new EditorRamp { Ramp = ramp, ResetCommand = new RelayCommand(() => { }) };
        var window = TestWindow.Show(new Border { Padding = new Thickness(20), Child = editor }, 340, 300);
        TestWindow.Render();
        return new Shown(window, editor);
    }

    private static T Part<T>(EditorRamp editor, string name) where T : Control => Parts.Find<T>(editor, name);

    private static Popup PopupOf(EditorRamp editor) => Part<ToggleButton>(editor, "PART_Color").GetLogicalDescendants().OfType<Popup>().Single();

    // The picker is in the popup, out of the visual tree while the popup is closed.
    private static ColorPickerFull Picker(EditorRamp editor) =>
        (ColorPickerFull)((DropdownFrame)PopupOf(editor).Child!).Content!;

    private static ToggleButton[] Handles(EditorRamp editor) =>
        Part<Canvas>(editor, "PART_Handles").Children.OfType<ToggleButton>().ToArray();

    private static void Click(Shown shown, Control target) =>
        PointerInput.Click(shown.Window, target, MouseButton.Left);

    // The lower half of the handle, out of the bar.
    private static Point OnHandle(Shown shown, int index)
    {
        var handle = Handles(shown.Editor)[index];
        return handle.TranslatePoint(new Point(handle.Bounds.Width / 2, handle.Bounds.Height * 0.75), shown.Window)!.Value;
    }

    // The point where the center of a handle at that position is: the handles run from half a handle to the width minus half a handle.
    private static Point OnHandles(Shown shown, double position)
    {
        var canvas = Part<Canvas>(shown.Editor, "PART_Handles");
        var size = Handles(shown.Editor)[0].Bounds.Width;
        return canvas.TranslatePoint(new Point(size / 2 + (canvas.Bounds.Width - size) * position, canvas.Bounds.Height * 0.75), shown.Window)!.Value;
    }

    private static void Hold(Shown shown, Point at)
    {
        shown.Window.MouseMove(at);
        shown.Window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void MoveTo(Shown shown, Point to, RawInputModifiers modifiers)
    {
        shown.Window.MouseMove(to, RawInputModifiers.LeftMouseButton | modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static void MoveTo(Shown shown, Point to)
    {
        shown.Window.MouseMove(to);
        Dispatcher.UIThread.RunJobs();
    }

    private static void RightClick(Shown shown, Point at)
    {
        shown.Window.MouseDown(at, MouseButton.Right);
        shown.Window.MouseUp(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
    }

    private static string[] WordsOf(EditorRamp editor) => KeyHintSource.GetHints(editor)!.Select(hint => hint.Words).ToArray();

    private static readonly string[] IdleWords = ["select", "move", "remove", "menu"];

    private static void Release(Shown shown, Point at)
    {
        shown.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static float[] Positions(EditorRamp editor) => editor.Ramp!.Stops.Select(stop => stop.Position).ToArray();

    [AvaloniaFact]
    public void Template_Applied_HasTheParts()
    {
        var shown = Show();

        Assert.NotNull(Part<Button>(shown.Editor, "PART_Add"));
        Assert.NotNull(Part<Button>(shown.Editor, "PART_Remove"));
        Assert.NotNull(Part<Control>(shown.Editor, "PART_Bar"));
        Assert.NotNull(Part<Canvas>(shown.Editor, "PART_Handles"));
        Assert.NotNull(Part<DragValueInteger>(shown.Editor, "PART_Index"));
        Assert.NotNull(Part<DragValue>(shown.Editor, "PART_Position"));
        Assert.NotNull(Part<ToggleButton>(shown.Editor, "PART_Color"));
        Assert.NotNull(Picker(shown.Editor));
    }

    [AvaloniaFact]
    public void Hints_AnEditor_GivesTheSharedHintsWithDelete()
    {
        var first = new EditorRamp();
        var second = new EditorRamp();

        var hints = KeyHintSource.GetHints(first)!;
        Assert.Same(hints, KeyHintSource.GetHints(second));
        Assert.Equal(IdleWords, WordsOf(first));
        Assert.Equal(["Delete"], hints.Single(hint => hint.Words == "remove").Keys);
    }

    [AvaloniaFact]
    public void Hints_DuringADragAndAfterTheRelease_AreTheDraggingHintsThenTheIdleHints()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        Assert.Same(ValueKeyHints.Dragging, KeyHintSource.GetHints(shown.Editor));
        MoveTo(shown, OnHandles(shown, 0.5));
        Assert.Same(ValueKeyHints.Dragging, KeyHintSource.GetHints(shown.Editor));
        Release(shown, OnHandles(shown, 0.5));

        Assert.Equal(IdleWords, WordsOf(shown.Editor));
    }

    [AvaloniaFact]
    public void Hints_AfterASecondDragThatARightClickCancels_AreTheIdleHintsAndTheStopIsBack()
    {
        var shown = Show(RampEdit.Default());
        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.5));
        Release(shown, OnHandles(shown, 0.5));

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.75));
        Assert.Equal(0.75f, shown.Editor.Ramp!.Active.Position, 2);
        Assert.Same(ValueKeyHints.Dragging, KeyHintSource.GetHints(shown.Editor));
        RightClick(shown, OnHandles(shown, 0.75));

        Assert.Equal(0.5f, shown.Editor.Ramp!.Active.Position, 2);
        Assert.Equal(IdleWords, WordsOf(shown.Editor));
    }

    [AvaloniaFact]
    public void Drag_WithShift_MovesTheStopByATenthOfTheMove()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.5), RawInputModifiers.Shift);
        Release(shown, OnHandles(shown, 0.5));

        Assert.Equal(0.05f, shown.Editor.Ramp!.Stops[0].Position, 2);
    }

    [AvaloniaFact]
    public void Drag_WithCtrl_SnapsTheStopToATenthOfTheRamp()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.33), RawInputModifiers.Control);
        Release(shown, OnHandles(shown, 0.33));

        Assert.Equal(0.3f, shown.Editor.Ramp!.Stops[0].Position, 4);
    }

    [AvaloniaFact]
    public void Drag_ShiftPressedInTheMiddle_MovesOnFromThePlaceOfTheStop()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.4));
        Assert.Equal(0.4f, shown.Editor.Ramp!.Stops[0].Position, 2);
        MoveTo(shown, OnHandles(shown, 0.6), RawInputModifiers.Shift);
        Release(shown, OnHandles(shown, 0.6));

        Assert.Equal(0.42f, shown.Editor.Ramp!.Stops[0].Position, 2);
    }

    [AvaloniaFact]
    public void Drag_CtrlReleasedInTheMiddle_MovesOnFromThePlaceOfThePointer()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.33), RawInputModifiers.Control);
        Assert.Equal(0.3f, shown.Editor.Ramp!.Stops[0].Position, 4);
        MoveTo(shown, OnHandles(shown, 0.36));
        Release(shown, OnHandles(shown, 0.36));

        Assert.Equal(0.36f, shown.Editor.Ramp!.Stops[0].Position, 2);
    }

    [AvaloniaFact]
    public void Drag_FarOutsideTheTrackAndBack_MovesTheStopAtOnce()
    {
        var shown = Show(RampEdit.Default());
        var end = OnHandles(shown, 1);
        var quarter = end.X - OnHandles(shown, 0.75).X;

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.5));
        MoveTo(shown, end + new Vector(400, 0));
        Assert.Equal(1f, shown.Editor.Ramp!.Active.Position, 2);
        MoveTo(shown, end + new Vector(400 - quarter, 0));
        Release(shown, end + new Vector(400 - quarter, 0));

        Assert.Equal(0.75f, shown.Editor.Ramp!.Active.Position, 2);
    }

    [AvaloniaFact]
    public void Ramp_TwoEditors_HaveTheirOwnDefault()
    {
        var first = new EditorRamp();
        var second = new EditorRamp();

        Assert.NotNull(first.Ramp);
        Assert.NotSame(first.Ramp, second.Ramp);
    }

    [AvaloniaFact]
    public void IndexField_Default_HasNoCaptionColumnAndCentersItsValue()
    {
        var shown = Show();
        var index = Part<DragValueInteger>(shown.Editor, "PART_Index");

        var display = index.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "valueDisplay");
        var center = display.TranslatePoint(new Point(display.Bounds.Width / 2, 0), index)!.Value.X;
        Assert.InRange(center, index.Bounds.Width / 2 - 2, index.Bounds.Width / 2 + 2);
    }

    [AvaloniaFact]
    public void Handles_Default_AreTwoAndTheLastIsChecked()
    {
        var shown = Show();

        var handles = Handles(shown.Editor);
        Assert.Equal(2, handles.Length);
        Assert.False(handles[0].IsChecked);
        Assert.True(handles[1].IsChecked);
    }

    [AvaloniaFact]
    public void Handles_Default_HaveASquareBodyAndAWhiteTipOnTheActiveOne()
    {
        var shown = Show();

        var handles = Handles(shown.Editor);
        var body = Parts.Find<Control>(handles[1], "body");
        var tip = Parts.Find<Shape>(handles[1], "tip");
        var white = (SolidColorBrush)shown.Editor.FindResource("ActiveForegroundBrush")!;
        Assert.Equal(body.Bounds.Width, body.Bounds.Height);
        Assert.Equal(white.Color, ((SolidColorBrush)tip.Fill!).Color);
        Assert.Equal(Color.Parse("#FF000000"), ((SolidColorBrush)Parts.Find<Shape>(handles[0], "tip").Fill!).Color);
    }

    // The line of the active stop ends at the bottom of the handle and shows RampHandleOverhang above the tip.
    [AvaloniaFact]
    public void Handles_Default_ShowTheLineOfTheActiveStopAboveTheTip()
    {
        var shown = Show();

        var handle = Handles(shown.Editor)[1];
        var line = Parts.Find<Control>(handle, "markerLine");
        var tip = Parts.Find<Shape>(handle, "tip");
        var lineTop = line.TranslatePoint(default, handle)!.Value.Y;
        var lineBottom = line.TranslatePoint(new Point(0, line.Bounds.Height), handle)!.Value.Y;
        Assert.True(line.IsEffectivelyVisible);
        Assert.Equal(handle.Bounds.Height, lineBottom);
        Assert.Equal(tip.Bounds.Y - Tokens.Get<double>("RampHandleOverhang"), lineTop);
    }

    [AvaloniaFact]
    public void Handles_Default_SitOnThePositionsOfTheStops()
    {
        var shown = Show();
        var canvas = Part<Canvas>(shown.Editor, "PART_Handles");

        // A handle at 0 sits at the left edge, a handle at 1 at the right edge: no handle is cropped.
        var handles = Handles(shown.Editor);
        Assert.Equal(0, Canvas.GetLeft(handles[0]), 3);
        Assert.Equal(canvas.Bounds.Width - handles[1].Bounds.Width, Canvas.GetLeft(handles[1]), 3);
    }

    [AvaloniaFact]
    public void PressHandle_TheFirst_SelectsItAndTheFieldsShowIt()
    {
        var shown = Show();

        Click(shown, Handles(shown.Editor)[0]);

        Assert.Equal(0, shown.Editor.Ramp!.ActiveIndex);
        Assert.True(Handles(shown.Editor)[0].IsChecked);
        Assert.False(Handles(shown.Editor)[1].IsChecked);
        Assert.Equal(0, Part<DragValueInteger>(shown.Editor, "PART_Index").Value);
        Assert.Equal(0, Part<DragValue>(shown.Editor, "PART_Position").Value);
        Assert.Equal(Colors.Black, Picker(shown.Editor).SelectedColor);
    }

    [AvaloniaFact]
    public void Drag_TheFirstHandleToTheMiddle_MovesItToHalfAndKeepsTheOrder()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.25));
        MoveTo(shown, OnHandles(shown, 0.5));
        Release(shown, OnHandles(shown, 0.5));

        Assert.Equal([0.5f, 1f], Positions(shown.Editor), (a, b) => System.Math.Abs(a - b) < 0.01f);
        Assert.Equal(0, shown.Editor.Ramp!.ActiveIndex);
        Assert.True(Handles(shown.Editor)[0].IsChecked);
    }

    [AvaloniaFact]
    public void Drag_PastTheNextHandle_ChangesTheIndexOfTheStopAndKeepsItActive()
    {
        var ramp = RampEdit.Default();
        ramp.Add(0.25f);
        var shown = Show(ramp);

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.5));
        MoveTo(shown, OnHandles(shown, 0.75));
        Release(shown, OnHandles(shown, 0.75));

        Assert.Equal([0.25f, 0.75f, 1f], Positions(shown.Editor), (a, b) => System.Math.Abs(a - b) < 0.01f);
        Assert.Equal(1, ramp.ActiveIndex);
        Assert.Equal("#FF000000", ramp.Active.Color);
        Assert.True(Handles(shown.Editor)[1].IsChecked);
    }

    [AvaloniaFact]
    public void Drag_RightPress_GivesTheStartPositionBackAndOpensNoMenu()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.25));
        MoveTo(shown, OnHandles(shown, 0.5));
        Assert.Equal(0.5f, shown.Editor.Ramp!.Active.Position, 2);
        var at = OnHandles(shown, 0.5);
        shown.Window.MouseDown(at, MouseButton.Right);
        shown.Window.MouseUp(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        MoveTo(shown, OnHandles(shown, 0.75));
        Release(shown, OnHandles(shown, 0.75));

        Assert.Equal([0f, 1f], Positions(shown.Editor));
        Assert.Equal(0, shown.Editor.Ramp!.ActiveIndex);
        Assert.NotEqual(true, shown.Editor.ContextMenu?.IsOpen);
    }

    [AvaloniaFact]
    public void Drag_LeftPressOutside_KeepsThePositionAndEndsTheDrag()
    {
        var shown = Show(RampEdit.Default());

        Hold(shown, OnHandle(shown, 0));
        MoveTo(shown, OnHandles(shown, 0.25));
        MoveTo(shown, OnHandles(shown, 0.5));
        shown.Window.MouseDown(new Point(5, 5), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        MoveTo(shown, OnHandles(shown, 0.75));
        Release(shown, OnHandles(shown, 0.75));

        Assert.Equal([0.5f, 1f], Positions(shown.Editor), (a, b) => System.Math.Abs(a - b) < 0.01f);
    }

    [AvaloniaFact]
    public void DeleteKey_AfterAPressOnAHandle_RemovesTheActiveStop()
    {
        var ramp = RampEdit.Default();
        ramp.Add(0.25f);
        var shown = Show(ramp);

        Click(shown, Handles(shown.Editor)[1]);
        KeyInput.PressOnFocus(shown.Editor, Key.Delete);

        Assert.True(shown.Editor.IsFocused);
        Assert.Equal([0f, 1f], Positions(shown.Editor));
    }

    [AvaloniaFact]
    public void DeleteKey_InAField_RemovesNoStop()
    {
        var ramp = RampEdit.Default();
        ramp.Add(0.25f);
        var shown = Show(ramp);

        KeyInput.Press(Part<DragValue>(shown.Editor, "PART_Position"), Key.Delete);

        Assert.Equal(3, ramp.Stops.Count);
    }

    [AvaloniaFact]
    public void PressBar_BetweenTheHandles_AddsNoStop()
    {
        var shown = Show();
        var bar = Part<Control>(shown.Editor, "PART_Bar");
        var quarter = bar.TranslatePoint(new Point(bar.Bounds.Width / 4, bar.Bounds.Height / 4), shown.Window)!.Value;

        PointerInput.Click(shown.Window, bar, MouseButton.Left, quarter);

        Assert.Equal(2, shown.Editor.Ramp!.Stops.Count);
        Assert.Equal(2, Handles(shown.Editor).Length);
    }

    [AvaloniaFact]
    public void Handles_AStopWithAlpha_ShowTheColorOfTheStopWithoutTheAlpha()
    {
        var ramp = RampEdit.Default();
        ramp.SetColor("#80FF0000");
        var shown = Show(ramp);

        var handle = Handles(shown.Editor)[1];
        Assert.Equal(Color.Parse("#80FF0000"), ((SolidColorBrush)handle.Background!).Color);
        Assert.Equal(Color.Parse("#FFFF0000"), ((SolidColorBrush)Parts.Find<Border>(handle, "body").Background!).Color);
    }

    [AvaloniaFact]
    public void Add_Click_RefreshesTheBrushOfTheBar()
    {
        var shown = Show();

        Click(shown, Part<Button>(shown.Editor, "PART_Add"));

        var brush = Assert.IsType<LinearGradientBrush>(Part<Border>(shown.Editor, "PART_Fill").Background);
        Assert.Equal(3, brush.GradientStops.Count);
    }

    [AvaloniaFact]
    public void Add_Click_AddsAStopBetween()
    {
        var shown = Show();

        Click(shown, Part<Button>(shown.Editor, "PART_Add"));

        var ramp = shown.Editor.Ramp!;
        Assert.Equal([0f, 0.5f, 1f], ramp.Stops.Select(stop => stop.Position).ToArray());
        Assert.Equal(1, ramp.ActiveIndex);
        Assert.Equal(3, Handles(shown.Editor).Length);
    }

    [AvaloniaFact]
    public void Remove_Click_KeepsTwoStops()
    {
        var shown = Show();

        Click(shown, Part<Button>(shown.Editor, "PART_Remove"));

        Assert.Equal(2, shown.Editor.Ramp!.Stops.Count);
        Assert.Equal(2, Handles(shown.Editor).Length);
    }

    [AvaloniaFact]
    public void Remove_ClickAfterAdd_RemovesTheActiveStop()
    {
        var shown = Show();
        Click(shown, Part<Button>(shown.Editor, "PART_Add"));

        Click(shown, Part<Button>(shown.Editor, "PART_Remove"));

        Assert.Equal([0f, 1f], shown.Editor.Ramp!.Stops.Select(stop => stop.Position).ToArray());
    }

    [AvaloniaFact]
    public void PositionField_AChange_MovesTheActiveStop()
    {
        var shown = Show();

        Part<DragValue>(shown.Editor, "PART_Position").Value = 0.75;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.75f, shown.Editor.Ramp!.Active.Position);
        Assert.Equal(1, shown.Editor.Ramp.ActiveIndex);
    }

    [AvaloniaFact]
    public void PositionField_AfterAPasteIntoIt_StillFollowsTheSelectedStop()
    {
        var shown = Show();
        var position = Part<DragValue>(shown.Editor, "PART_Position");
        ((IValueText)position).PasteValueText("0.75");
        Dispatcher.UIThread.RunJobs();

        Click(shown, Handles(shown.Editor)[0]);

        Assert.Equal(0, position.Value, 3);
    }

    [AvaloniaFact]
    public void PositionField_AfterATypedEdit_StillFollowsTheSelectedStop()
    {
        var shown = Show();
        var position = Part<DragValue>(shown.Editor, "PART_Position");
        position.GetVisualDescendants().OfType<NumericInput>().First().Value = 0.75;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0.75f, shown.Editor.Ramp!.Active.Position);

        Click(shown, Handles(shown.Editor)[0]);

        Assert.Equal(0, position.Value, 3);
    }

    [AvaloniaFact]
    public void IndexField_AChange_SelectsTheStop()
    {
        var shown = Show();

        Part<DragValueInteger>(shown.Editor, "PART_Index").Value = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, shown.Editor.Ramp!.ActiveIndex);
        Assert.True(Handles(shown.Editor)[0].IsChecked);
    }

    [AvaloniaFact]
    public void ActiveIndex_AChangeFromOutside_SelectsTheStopAndTheFieldShowsIt()
    {
        var shown = Show();

        shown.Editor.ActiveIndex = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, shown.Editor.Ramp!.ActiveIndex);
        Assert.True(Handles(shown.Editor)[0].IsChecked);
        Assert.Equal(0, Part<DragValueInteger>(shown.Editor, "PART_Index").Value);
    }

    [AvaloniaFact]
    public void ActivePosition_AChangeFromOutside_MovesTheActiveStopAndTheFieldShowsIt()
    {
        var shown = Show();

        shown.Editor.ActivePosition = 0.75;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.75f, shown.Editor.Ramp!.Active.Position);
        Assert.Equal(1, shown.Editor.Ramp.ActiveIndex);
        Assert.Equal(0.75, Part<DragValue>(shown.Editor, "PART_Position").Value, 3);
    }

    [AvaloniaFact]
    public void Picker_AColor_WritesTheActiveStop()
    {
        var shown = Show();

        Picker(shown.Editor).SelectedColor = Color.FromArgb(0x80, 0x10, 0x20, 0x30);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("#80102030", shown.Editor.Ramp!.Active.Color);
        Assert.Equal("#FF000000", shown.Editor.Ramp.Stops[0].Color);
    }

    [AvaloniaFact]
    public void ColorButton_AnotherActiveStop_ShowsItsColor()
    {
        var ramp = RampEdit.Default();
        var shown = Show(ramp);
        var button = Part<ToggleButton>(shown.Editor, "PART_Color");
        Assert.Equal(Colors.White, ((ISolidColorBrush)button.Background!).Color);

        ramp.Select(0);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Colors.Black, ((ISolidColorBrush)button.Background!).Color);
        Assert.Equal("#FF000000", ramp.Stops[0].Color);
        Assert.Equal("#FFFFFFFF", ramp.Stops[1].Color);
    }

    // The picker of the color button opens under the button, joined to it and with the width of the picker, and above it when there is no room below.

    [AvaloniaFact]
    public void ColorButton_OpenWithRoomBelow_JoinsThePickerUnderTheButton()
    {
        var shown = Show();
        var button = Part<ToggleButton>(shown.Editor, "PART_Color");
        var popup = PopupOf(shown.Editor);

        button.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var panel = Parts.Find<Border>(popup.Child!, "PART_Surface");
        Assert.Equal(button.PointToScreen(default).X, panel.PointToScreen(default).X);
        Assert.Equal(button.PointToScreen(new Point(0, button.Bounds.Height)).Y + Tokens.Get<double>("SpacingStitched"), panel.PointToScreen(default).Y);
        Assert.Equal(226, panel.Bounds.Width);
        Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup.Child!));
    }

    [AvaloniaFact]
    public void ColorButton_OpenInAWideEditor_KeepsTheWidthOfThePicker()
    {
        var editor = new EditorRamp { Ramp = RampEdit.Default(), ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(new Border { Padding = new Thickness(20), Child = editor }, 800, 1000);
        var button = Part<ToggleButton>(editor, "PART_Color");
        var popup = PopupOf(editor);

        button.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(button.Bounds.Width > 226);
        Assert.Equal(226, Parts.Find<Border>(popup.Child!, "PART_Surface").Bounds.Width);
    }

    [AvaloniaFact]
    public void ColorButton_OpenWithNoRoomBelow_JoinsThePickerAboveTheButton()
    {
        var editor = new EditorRamp { Ramp = RampEdit.Default(), ResetCommand = new RelayCommand(() => { }), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom };
        TestWindow.Show(new Border { Padding = new Thickness(20), Child = editor }, 340, 1280);
        var button = Part<ToggleButton>(editor, "PART_Color");
        var popup = PopupOf(editor);

        button.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var panel = Parts.Find<Border>(popup.Child!, "PART_Surface");
        Assert.Equal(button.PointToScreen(default).Y - Tokens.Get<double>("SpacingStitched"), panel.PointToScreen(new Point(0, panel.Bounds.Height)).Y, 0.51);
        Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup.Child!));
        Assert.Contains(TogglePopup.DropdownUpClass, button.Classes);
    }

    [AvaloniaFact]
    public void Ramp_AnotherInstance_StopsFollowingTheOldOne()
    {
        var old = RampEdit.Default();
        var shown = Show(old);
        shown.Editor.Ramp = RampEdit.Default();

        old.AddBetween();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, Handles(shown.Editor).Length);
    }

    [AvaloniaFact]
    public void ValueText_CopyThenPaste_GivesTheSameStops()
    {
        var ramp = RampEdit.Default();
        ramp.Add(0.25f);
        ramp.SetColor("#80102030");
        var shown = Show(ramp);
        var valueText = (IValueText)shown.Editor;

        var text = valueText.CopyValueText();
        var other = new EditorRamp();
        Assert.True(((IValueText)other).CanPasteValueText(text));
        ((IValueText)other).PasteValueText(text);

        Assert.Equal("#FF000000@0,#80102030@0.25,#FFFFFFFF@1", text);
        Assert.Equal(text, RampText.Format(other.Ramp!));
    }

    [AvaloniaFact]
    public void ValueText_Paste_KeepsTheSameRampAndLoadsThePastedStops()
    {
        var shown = Show();
        var ramp = shown.Editor.Ramp;

        ((IValueText)shown.Editor).PasteValueText("#FF102030@0,#FF405060@0.5,#FF708090@1");

        Assert.Same(ramp, shown.Editor.Ramp);
        Assert.Equal("#FF102030@0,#FF405060@0.5,#FF708090@1", RampText.Format(shown.Editor.Ramp!));
    }

    [AvaloniaFact]
    public void ValueText_PasteOutOfOrder_GivesTheStopsInTheOrderOfThePosition()
    {
        var shown = Show();

        ((IValueText)shown.Editor).PasteValueText("#FF708090@1,#FF102030@0,#FF405060@0.5");

        Assert.Equal("#FF102030@0,#FF405060@0.5,#FF708090@1", RampText.Format(shown.Editor.Ramp!));
        Assert.Equal(2, shown.Editor.Ramp!.ActiveIndex);
    }

    [AvaloniaFact]
    public void ValueText_NotAGradient_CannotBePasted()
    {
        IValueText valueText = new EditorRamp();

        Assert.False(valueText.CanPasteValueText("#FF000000@0"));
        Assert.False(valueText.CanPasteValueText("red"));
        Assert.False(valueText.CanPasteValueText("#FF000000@0,#FFFFFFFF@2"));
    }

    [AvaloniaTheory]
    [InlineData("#FF000000@NaN,#FFFFFFFF@1")]
    [InlineData("#FF000000@0,#FF808080@NaN,#FFFFFFFF@1")]
    [InlineData("#FF000000@0,#FFFFFFFF@Infinity")]
    [InlineData("#FF000000@0,#FFFFFFFF@")]
    public void ValueText_APositionThatIsNotANumberFromZeroToOne_KeepsTheStops(string text)
    {
        var shown = Show();
        var before = RampText.Format(shown.Editor.Ramp!);
        IValueText valueText = shown.Editor;

        Assert.False(valueText.CanPasteValueText(text));
        valueText.PasteValueText(text);

        Assert.Equal(before, RampText.Format(shown.Editor.Ramp!));
    }

    [AvaloniaTheory]
    [InlineData("PART_Index")]
    [InlineData("PART_Position")]
    public void RightClick_OnAFieldOfTheStop_OpensTheMenuOfTheRamp(string part)
    {
        var shown = Show();
        var field = Part<DragValue>(shown.Editor, part);

        PointerInput.Click(shown.Window, field, MouseButton.Right);

        Assert.Null(field.ContextMenu);
        Assert.True(shown.Editor.ContextMenu!.IsOpen);
    }
}
