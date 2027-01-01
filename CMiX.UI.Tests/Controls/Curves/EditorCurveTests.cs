// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves;

// The curve editor: the graph keeps its aspect, a press adds or selects a point, and a drag moves the selection.
public class EditorCurveTests
{
    private const double EditorWidth = 300;
    private const float Near = 0.01f;

    private sealed record Shown(Window Window, EditorCurve Editor);

    // The editor is in a stack, as in a card. The window has room around it, so the mouse reaches the points at the edges.
    private static Shown Show(CurveEdit curve, CurveAxis axis)
    {
        var editor = new EditorCurve { Curve = curve, Axis = axis, Width = EditorWidth };
        var card = new StackPanel();
        card.Children.Add(editor);
        var window = TestWindow.Show(new Border { Padding = new Thickness(20), Child = card }, 340, 400);
        TestWindow.Render();
        return new Shown(window, editor);
    }

    private static Shown Show(CurveEdit curve) => Show(curve, CurveAxis.Value);

    // The place of a point of unit space in the window, with Y up.
    private static Point At(Shown shown, double x, double y)
    {
        var size = shown.Editor.Bounds.Size;
        return shown.Editor.TranslatePoint(new Point(x * size.Width, size.Height - y * size.Height), shown.Window)!.Value;
    }

    private static void Hold(Shown shown, Point at)
    {
        shown.Window.MouseMove(at);
        shown.Window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void MoveTo(Shown shown, Point to)
    {
        shown.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Release(Shown shown, Point at)
    {
        shown.Window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static CurveEdit WithMiddlePoint()
    {
        var curve = CurveEdit.Identity();
        curve.Add(0.5f, 0.5f);
        return curve;
    }

    [AvaloniaFact]
    public void Measure_ValueAxis_IsSquare()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Value);

        Assert.Equal(EditorWidth, shown.Editor.Bounds.Width);
        Assert.Equal(EditorWidth, shown.Editor.Bounds.Height);
    }

    [AvaloniaFact]
    public void Measure_TimeAxis_IsTwiceAsWideAsHigh()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

        Assert.Equal(EditorWidth, shown.Editor.Bounds.Width);
        Assert.Equal(EditorWidth / 2, shown.Editor.Bounds.Height);
    }

    [AvaloniaFact]
    public void Press_OnEmptySpace_AddsAPoint()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve);

        PointerInput.Click(shown.Window, At(shown, 0.5, 0.25));

        Assert.Equal(3, curve.Points.Count);
        Assert.Equal(0.5f, curve.Points[1].X, Near);
        Assert.Equal(0.25f, curve.Points[1].Y, Near);
        Assert.Equal([1], curve.Selection);
    }

    [AvaloniaFact]
    public void Drag_APoint_MovesIt()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.6, 0.6));
        MoveTo(shown, At(shown, 0.75, 0.75));
        Release(shown, At(shown, 0.75, 0.75));

        Assert.Equal(3, curve.Points.Count);
        Assert.Equal(0.75f, curve.Points[1].X, Near);
        Assert.Equal(0.75f, curve.Points[1].Y, Near);
    }

    private static void MoveTo(Shown shown, Point to, RawInputModifiers modifiers)
    {
        shown.Window.MouseMove(to, RawInputModifiers.LeftMouseButton | modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static CurveEdit WithMiddlePointOnAGridOfEight()
    {
        var curve = WithMiddlePoint();
        curve.GridColumns = 8;
        curve.GridRows = 8;
        return curve;
    }

    [AvaloniaFact]
    public void Drag_WithoutModifiers_MovesThePointOffTheGrid()
    {
        var curve = WithMiddlePointOnAGridOfEight();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.55, 0.55));
        MoveTo(shown, At(shown, 0.57, 0.57));
        Release(shown, At(shown, 0.57, 0.57));

        Assert.Equal(0.57f, curve.Points[1].X, Near);
        Assert.Equal(0.57f, curve.Points[1].Y, Near);
    }

    [AvaloniaFact]
    public void ShiftDrag_APoint_MovesItByATenthOfTheDrag()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.6, 0.6), RawInputModifiers.Shift);
        MoveTo(shown, At(shown, 0.7, 0.7), RawInputModifiers.Shift);
        Release(shown, At(shown, 0.7, 0.7));

        Assert.Equal(0.52f, curve.Points[1].X, Near);
        Assert.Equal(0.52f, curve.Points[1].Y, Near);
    }

    [AvaloniaFact]
    public void CtrlDrag_APoint_PutsThePointOnTheGrid()
    {
        var curve = WithMiddlePointOnAGridOfEight();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.55, 0.55), RawInputModifiers.Control);
        MoveTo(shown, At(shown, 0.57, 0.57), RawInputModifiers.Control);
        Release(shown, At(shown, 0.57, 0.57));

        Assert.Equal(0.625f, curve.Points[1].X, 0.0001f);
        Assert.Equal(0.625f, curve.Points[1].Y, 0.0001f);
    }

    [AvaloniaFact]
    public void CtrlPress_OnEmptySpace_AddsThePointOnTheGrid()
    {
        var curve = CurveEdit.Identity();
        curve.GridColumns = 8;
        curve.GridRows = 8;
        var shown = Show(curve);
        var at = At(shown, 0.57, 0.3);

        shown.Window.MouseMove(at, RawInputModifiers.Control);
        shown.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        shown.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, curve.Points.Count);
        Assert.Equal(0.625f, curve.Points[1].X, 0.0001f);
        Assert.Equal(0.25f, curve.Points[1].Y, 0.0001f);
    }

    [AvaloniaFact]
    public void RightPress_DuringADrag_PutsThePointBack()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.6, 0.6));
        MoveTo(shown, At(shown, 0.75, 0.75));
        Assert.Equal(0.75f, curve.Points[1].X, Near);
        var at = At(shown, 0.75, 0.75);
        shown.Window.MouseDown(at, MouseButton.Right);
        shown.Window.MouseUp(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        MoveTo(shown, At(shown, 0.25, 0.25));
        Release(shown, At(shown, 0.25, 0.25));

        Assert.Equal(new CurvePoint(0.5f, 0.5f, CurvePointShape.Smooth, 0f), curve.Points[1]);
        Assert.Equal([1], curve.Selection);
        Assert.NotEqual(true, shown.Editor.ContextMenu?.IsOpen);
    }

    private static void PressEscape(Shown shown)
    {
        shown.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Escape_DuringADragOfAPoint_PutsThePointBack()
    {
        var curve = CurveEdit.Identity();
        curve.Add(0.25f, 0.25f);
        curve.Add(0.5f, 0.5f);
        curve.SelectAlso(1);
        var points = curve.Points.ToArray();
        var selection = curve.Selection.ToArray();
        var shown = Show(curve);

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.55, 0.6));
        MoveTo(shown, At(shown, 0.6, 0.75));
        Assert.Equal(0.6f, curve.Points[2].X, Near);
        Assert.Equal(0.35f, curve.Points[1].X, Near);
        PressEscape(shown);
        MoveTo(shown, At(shown, 0.3, 0.3));
        Release(shown, At(shown, 0.3, 0.3));

        Assert.Equal(points, curve.Points);
        Assert.Equal(selection, curve.Selection);
    }

    [AvaloniaFact]
    public void ShiftPress_OnAPoint_AddsItToTheSelection()
    {
        var curve = CurveEdit.Identity();
        curve.Add(0.25f, 0.25f);
        curve.Add(0.75f, 0.75f);
        var points = curve.Points.ToArray();
        var shown = Show(curve);

        var at = At(shown, 0.25, 0.25);
        shown.Window.MouseMove(at, RawInputModifiers.Shift);
        shown.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Shift);
        shown.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([1, 2], Sorted(curve.Selection));
        Assert.Equal(points, curve.Points);
    }

    private static int[] Sorted(IReadOnlyList<int> selection)
    {
        return selection.OrderBy(i => i).ToArray();
    }

    private static KeyEventArgs Press(EditorCurve editor, Key key, KeyModifiers modifiers)
    {
        var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers };
        editor.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
        return args;
    }

    private static KeyEventArgs Press(EditorCurve editor, Key key) => Press(editor, key, KeyModifiers.None);

    [AvaloniaFact]
    public void Key_Remove_RemovesTheSelection()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        var args = Press(shown.Editor, Key.Delete);

        Assert.True(args.Handled);
        Assert.Equal(2, curve.Points.Count);
        Assert.Empty(curve.Selection);
    }

    [AvaloniaFact]
    public void Key_NudgeRight_MovesTheSelection()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        Press(shown.Editor, Key.Right);

        Assert.Equal(0.51f, curve.Points[1].X, 0.0001f);
        Assert.Equal(0.5f, curve.Points[1].Y);
    }

    [AvaloniaFact]
    public void Key_ShiftNudgeRight_MovesByTheBigStep()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);

        var args = Press(shown.Editor, Key.Right, KeyModifiers.Shift);

        Assert.True(args.Handled);
        Assert.Equal(0.55f, curve.Points[1].X, 0.0001f);
    }

    [AvaloniaFact]
    public void Key_ShiftNudgeUpInTheTimeAxis_MovesYByTheBigStepAndXByColumns()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve, CurveAxis.Time);

        Press(shown.Editor, Key.Up, KeyModifiers.Shift);
        Press(shown.Editor, Key.Left);

        Assert.Equal(0.55f, curve.Points[1].Y, 0.0001f);
        Assert.Equal(0.5f - 1f / curve.GridColumns, curve.Points[1].X, 0.0001f);
    }

    [AvaloniaFact]
    public void Key_ShiftNudgeRightInTheTimeAxis_MovesXByFourColumns()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve, CurveAxis.Time);

        Press(shown.Editor, Key.Right, KeyModifiers.Shift);

        Assert.Equal(0.5f + 4f / curve.GridColumns, curve.Points[1].X, 0.0001f);
        Assert.Equal(0.5f, curve.Points[1].Y);
    }

    [AvaloniaFact]
    public void Key_ChangedGesture_ReplacesTheDefault()
    {
        var curve = WithMiddlePoint();
        var shown = Show(curve);
        shown.Editor.RemoveGesture = new KeyGesture(Key.X);

        Press(shown.Editor, Key.Delete);
        Assert.Equal(3, curve.Points.Count);

        Press(shown.Editor, Key.X);
        Assert.Equal(2, curve.Points.Count);
    }

    [AvaloniaFact]
    public void CopyPaste_ACurve_GivesTheSameCurve()
    {
        var source = WithMiddlePoint();
        source.Add(0.25f, 0.75f);
        var target = CurveEdit.Identity();
        var from = Show(source);
        var to = Show(target);
        var clipboard = new FakeClipboard();
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(from.Editor)!, clipboard);
        ClipboardText.SetClipboard(TopLevel.GetTopLevel(to.Editor)!, clipboard);

        Press(from.Editor, Key.C, KeyModifiers.Control);
        Press(to.Editor, Key.V, KeyModifiers.Control);

        Assert.Equal(source.Points, target.Points);
    }

    [AvaloniaTheory]
    [InlineData(Key.C)]
    [InlineData(Key.V)]
    public void Key_CopyOrPasteWithAClipboardThatFailsTwice_KeepsTheCurveAndTheNextCopyWorks(Key key)
    {
        var curve = WithMiddlePoint();
        var points = curve.Points.ToArray();
        var shown = Show(curve);
        var clipboard = new FakeClipboard { Error = new TimeoutException("busy") };
        ClipboardText.SetClipboard(shown.Window, clipboard);
        var errors = new List<string>();
        shown.Window.AddHandler(ClipboardText.FailedEvent, (_, e) => errors.Add(e.Error));

        Press(shown.Editor, key, KeyModifiers.Control);
        Press(shown.Editor, key, KeyModifiers.Control);
        Assert.Equal(["busy", "busy"], errors);
        Assert.Equal(points, curve.Points);

        clipboard.Error = null;
        Press(shown.Editor, Key.C, KeyModifiers.Control);

        Assert.Equal(((IValueText)shown.Editor).CopyValueText(), clipboard.Text);
        Assert.Equal(2, errors.Count);
    }

    [AvaloniaFact]
    public void Key_GridFinerAndCoarser_ChangeTheGridOfTheValueAxis()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve);

        Press(shown.Editor, Key.OemPeriod);
        Assert.Equal(16, curve.GridColumns);
        Assert.Equal(16, curve.GridRows);

        Press(shown.Editor, Key.OemComma);
        Press(shown.Editor, Key.OemComma);
        Press(shown.Editor, Key.OemComma);
        Assert.Equal(4, curve.GridColumns);
    }

    private static KeyHint HintOf(EditorCurve editor, string words) =>
        KeyHintSource.GetHints(editor)!.Single(hint => hint.Words == words);

    private static string[] WordsOf(EditorCurve editor) => KeyHintSource.GetHints(editor)!.Select(hint => hint.Words).ToArray();

    [AvaloniaFact]
    public void Move_OverTheCurve_ShowsTheIdleHints()
    {
        var shown = Show(CurveEdit.Identity());
        var editor = shown.Editor;

        shown.Window.MouseMove(At(shown, 0.5, 0.25));
        Dispatcher.UIThread.RunJobs();

        var hints = KeyHintPointer.GetContent(shown.Window)!.Hints;
        Assert.Equal(["add", "move", "remove", "move point", "copy / paste", "menu"], hints.Select(hint => hint.Words));
        Assert.Equal([ValueKeyHints.Click], HintOf(editor, "add").Keys);
        Assert.Equal([ValueKeyHints.Drag], HintOf(editor, "move").Keys);
        Assert.Equal([KeyGestureToTextConverter.TextOf(editor.RemoveGesture!)], HintOf(editor, "remove").Keys);
        Assert.Equal(new[] { editor.NudgeLeftGesture!, editor.NudgeRightGesture!, editor.NudgeUpGesture!, editor.NudgeDownGesture! }
            .Select(KeyGestureToTextConverter.TextOf), HintOf(editor, "move point").Keys);
        Assert.Equal([KeyGestureToTextConverter.TextOf(editor.CopyGesture!), KeyGestureToTextConverter.TextOf(editor.PasteGesture!)],
            HintOf(editor, "copy / paste").Keys);
        Assert.Equal([ValueKeyHints.RightClick], HintOf(editor, "menu").Keys);
    }

    [AvaloniaFact]
    public void Hints_AChangedGesture_GivesTheNewKey()
    {
        var editor = new EditorCurve();

        editor.RemoveGesture = new KeyGesture(Key.X);
        Assert.Equal(["X"], HintOf(editor, "remove").Keys);
        editor.CopyGesture = null;

        Assert.Equal([KeyGestureToTextConverter.TextOf(editor.PasteGesture!)], HintOf(editor, "copy / paste").Keys);
    }

    [AvaloniaFact]
    public void Hints_AChangedNudgeKey_ShowsTheNewKey()
    {
        var editor = new EditorCurve();

        editor.NudgeLeftGesture = new KeyGesture(Key.J);

        Assert.Equal("J", HintOf(editor, "move point").Keys[0]);
        Assert.Equal(4, HintOf(editor, "move point").Keys.Count);
    }

    [AvaloniaFact]
    public void Drag_APoint_ShowsTheDragHintsUntilTheRelease()
    {
        var shown = Show(WithMiddlePoint());

        Hold(shown, At(shown, 0.5, 0.5));
        MoveTo(shown, At(shown, 0.6, 0.6));
        var during = KeyHintSource.GetHints(shown.Editor)!;
        Release(shown, At(shown, 0.6, 0.6));

        Assert.Equal(["fine", "snap", "cancel"], during.Select(hint => hint.Words));
        Assert.Equal([ValueKeyHints.Shift, ValueKeyHints.Ctrl, ValueKeyHints.RightClick, ValueKeyHints.Escape],
            during.SelectMany(hint => hint.Keys));
        Assert.Equal(new[] { "add", "move", "remove", "move point", "copy / paste", "menu" }, WordsOf(shown.Editor));
    }

    [AvaloniaFact]
    public void Drag_ABend_ShowsNoSnap()
    {
        var shown = Show(CornerLine(), CurveAxis.Time);

        AltHold(shown, At(shown, 0.5, 0.25));
        MoveTo(shown, At(shown, 0.5, 0.2));
        var during = WordsOf(shown.Editor);
        Release(shown, At(shown, 0.5, 0.2));

        Assert.Equal(new[] { "fine", "cancel" }, during);
        Assert.Contains("bend", WordsOf(shown.Editor));
    }

    [AvaloniaFact]
    public void Hints_TheTimeAxis_AddsTheBend()
    {
        var editor = new EditorCurve { Axis = CurveAxis.Value };
        Assert.DoesNotContain(KeyHintSource.GetHints(editor)!, hint => hint.Words == "bend");

        editor.Axis = CurveAxis.Time;

        Assert.Contains(KeyHintSource.GetHints(editor)!, hint => hint.Words == "bend");
    }

    [AvaloniaFact]
    public void Hints_AReadOnlyEditor_GivesNoGesture()
    {
        var editor = new EditorCurve { IsReadOnly = true };

        Assert.Empty(KeyHintSource.GetHints(editor)!);
    }

    [AvaloniaFact]
    public void Gestures_TheDefaults_AreTheNineOfCurveGestureDefaults()
    {
        var editor = new EditorCurve();
        var gestures = new[]
        {
            editor.RemoveGesture, editor.NudgeLeftGesture, editor.NudgeRightGesture, editor.NudgeUpGesture, editor.NudgeDownGesture,
            editor.CopyGesture, editor.PasteGesture, editor.GridFinerGesture, editor.GridCoarserGesture,
        };

        Assert.Equal(CurveGestureDefaults.All.Select(d => d.Gesture), gestures);
    }

    private static void AltHold(Shown shown, Point at)
    {
        shown.Window.MouseMove(at, RawInputModifiers.Alt);
        shown.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Alt);
        Dispatcher.UIThread.RunJobs();
    }

    private static CurveEdit CornerLine()
    {
        var curve = CurveEdit.Identity();
        curve.Load(
        [
            new CurvePoint(0f, 0f, CurvePointShape.Corner, 0f),
            new CurvePoint(1f, 1f, CurvePointShape.Corner, 0f),
        ]);
        return curve;
    }

    [AvaloniaFact]
    public void AltDrag_OnASegment_ChangesTheBend()
    {
        var curve = CornerLine();
        var shown = Show(curve, CurveAxis.Time);

        AltHold(shown, At(shown, 0.5, 0.25));
        MoveTo(shown, At(shown, 0.5, 0.2));
        MoveTo(shown, At(shown, 0.5, 0.1));
        Release(shown, At(shown, 0.5, 0.1));

        Assert.Equal(2, curve.Points.Count);
        Assert.True(curve.Points[0].Bend > 0f);
        Assert.True(CurveEditMath.TimeAt(curve.Points, 0.5f) < 0.5f);
    }

    [AvaloniaFact]
    public void AltDrag_OnASmoothSegment_DoesNothing()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve, CurveAxis.Time);
        var changes = 0;
        curve.Changed += (_, _) => changes++;

        AltHold(shown, At(shown, 0.5, 0.25));
        MoveTo(shown, At(shown, 0.5, 0.2));
        MoveTo(shown, At(shown, 0.5, 0.1));
        Release(shown, At(shown, 0.5, 0.1));

        Assert.Equal(0, changes);
        Assert.Equal(2, curve.Points.Count);
        Assert.Equal(0f, curve.Points[0].Bend);
        Assert.Empty(curve.Selection);
    }

    [AvaloniaFact]
    public void RightPress_DuringABend_PutsTheBendBack()
    {
        var curve = CornerLine();
        var shown = Show(curve, CurveAxis.Time);

        AltHold(shown, At(shown, 0.5, 0.25));
        MoveTo(shown, At(shown, 0.5, 0.2));
        MoveTo(shown, At(shown, 0.5, 0.1));
        Assert.True(curve.Points[0].Bend > 0f);
        var at = At(shown, 0.5, 0.1);
        shown.Window.MouseDown(at, MouseButton.Right);
        shown.Window.MouseUp(at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        Release(shown, at);

        Assert.Equal(0f, curve.Points[0].Bend);
        Assert.NotEqual(true, shown.Editor.ContextMenu?.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_DuringABend_PutsTheBendBack()
    {
        var curve = CornerLine();
        var points = curve.Points.ToArray();
        var shown = Show(curve, CurveAxis.Time);

        AltHold(shown, At(shown, 0.5, 0.25));
        MoveTo(shown, At(shown, 0.5, 0.2));
        MoveTo(shown, At(shown, 0.5, 0.1));
        Assert.True(curve.Points[0].Bend > 0f);
        PressEscape(shown);
        MoveTo(shown, At(shown, 0.5, 0.05));
        Release(shown, At(shown, 0.5, 0.05));

        Assert.Equal(points, curve.Points);
        Assert.Equal([0], curve.Selection);
    }

    [AvaloniaFact]
    public void AltPress_OnEmptySpaceInTheValueAxis_AddsAPointAndNoBend()
    {
        var curve = CornerLine();
        var shown = Show(curve, CurveAxis.Value);

        AltHold(shown, At(shown, 0.5, 0.25));
        Release(shown, At(shown, 0.5, 0.25));

        Assert.Equal(3, curve.Points.Count);
        Assert.Equal(0.25f, curve.Points[1].Y, Near);
        Assert.Equal(0f, curve.Points[0].Bend);
        Assert.Equal([1], curve.Selection);
    }

    [AvaloniaFact]
    public void Key_GridFinerInTheTimeAxis_StepsTheCellsPerUnit()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve, CurveAxis.Time);

        Press(shown.Editor, Key.OemPeriod);
        Assert.Equal(6, shown.Editor.Grid.CellsPerUnit);
        Assert.Equal(24, curve.GridColumns);

        Press(shown.Editor, Key.OemPeriod);
        Press(shown.Editor, Key.OemPeriod);
        Assert.Equal(8, shown.Editor.Grid.CellsPerUnit);

        Press(shown.Editor, Key.OemComma);
        Assert.Equal(6, shown.Editor.Grid.CellsPerUnit);
        Assert.Equal(4, curve.GridRows);
    }

    [AvaloniaFact]
    public void Grid_AFraction_GivesOneColumnAtLeast()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve, CurveAxis.Time);

        shown.Editor.Grid = TimeGrid.Beats(0.5);
        Assert.Equal(2, curve.GridColumns);

        shown.Editor.Grid = TimeGrid.Beats(1d / 16);
        Assert.Equal(1, curve.GridColumns);
    }

    [AvaloniaFact]
    public void Grid_InTheValueAxis_KeepsTheSquareGridOfTheCurve()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve, CurveAxis.Value);
        var columns = curve.GridColumns;

        shown.Editor.Grid = TimeGrid.Beats(32);

        Assert.Equal(columns, curve.GridColumns);
        Assert.Equal(columns, curve.GridRows);
    }

    [AvaloniaFact]
    public void Grid_EightSeconds_GivesOneBandPerSecondWithItsStartAsLabel()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

        shown.Editor.Grid = TimeGrid.Seconds(8);

        var bands = GraphBands.Bands(shown.Editor.Grid, GraphFrame.BoxOf(shown.Editor));
        var width = shown.Editor.Bounds.Width;
        Assert.Equal(8, bands.Count);
        Assert.Equal(0, bands[0].Left, 3);
        Assert.Equal(width * 3 / 8, bands[3].Left, 3);
        Assert.Equal(width, bands[^1].Right, 3);
        Assert.Equal("0", GraphBands.Label(shown.Editor.Grid, 0));
        Assert.Equal("7", GraphBands.Label(shown.Editor.Grid, 7));
    }

    [AvaloniaFact]
    public void Grid_ThirtyTwoBeats_GivesOneBandPerBar()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

        shown.Editor.Grid = TimeGrid.Beats(32);

        Assert.Equal(8, GraphBands.Bands(shown.Editor.Grid, GraphFrame.BoxOf(shown.Editor)).Count);
        Assert.Equal("28", GraphBands.Label(shown.Editor.Grid, 7));
    }

    [AvaloniaFact]
    public void Grid_NotAWholeNumber_EndsWithAPartOfABand()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

        shown.Editor.Grid = TimeGrid.Seconds(2.5);

        var bands = GraphBands.Bands(shown.Editor.Grid, GraphFrame.BoxOf(shown.Editor));
        var width = shown.Editor.Bounds.Width;
        Assert.Equal(3, bands.Count);
        Assert.Equal(width * 0.2, bands[2].Width, 3);
        Assert.Equal(width, bands[2].Right, 3);
    }

    [AvaloniaFact]
    public void Grid_WithNoLength_GivesNoBands()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);

        shown.Editor.Grid = TimeGrid.Seconds(0);

        Assert.Empty(GraphBands.Bands(shown.Editor.Grid, GraphFrame.BoxOf(shown.Editor)));
    }

    [AvaloniaFact]
    public void PlaceOf_APlayheadInTheTimeAxis_IsAtItsPhase()
    {
        var curve = CurveEdit.Identity();
        var shown = Show(curve, CurveAxis.Time);
        Assert.Null(CurvePlayhead.PlaceOf(shown.Editor));

        shown.Editor.Playhead = 0.25;

        var place = CurvePlayhead.PlaceOf(shown.Editor);
        var size = shown.Editor.Bounds.Size;
        Assert.NotNull(place);
        Assert.Equal(size.Width * 0.25, place.Value.X, 3);
        Assert.Equal(size.Height * 0.75, place.Value.Y, 3);
    }

    [AvaloniaFact]
    public void PlaceOf_APlayheadInTheValueAxis_IsNull()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Value);

        shown.Editor.Playhead = 0.25;

        Assert.Null(CurvePlayhead.PlaceOf(shown.Editor));
    }

    [AvaloniaFact]
    public void Ghosts_Set_TakeNoInput()
    {
        var curve = CurveEdit.Identity();
        var ghost = new[]
        {
            new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f),
            new CurvePoint(0.5f, 0.25f, CurvePointShape.Smooth, 0f),
            new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
        };
        var shown = Show(curve);
        shown.Editor.Ghosts = [ghost.ToArray()];

        PointerInput.Click(shown.Window, At(shown, 0.5, 0.25));

        Assert.Equal(3, curve.Points.Count);
        Assert.Equal([1], curve.Selection);
        Assert.Equal(ghost, shown.Editor.Ghosts![0]);
    }

    [AvaloniaFact]
    public void BrushAt_ABrushOrNone_GivesTheDimmedColorOrTheGray()
    {
        var shown = Show(CurveEdit.Identity());
        var red = new SolidColorBrush(Colors.Red);
        shown.Editor.GhostBrushes = [red, null];
        var dimmed = (double)shown.Editor.FindResource("OpacityDimmed")!;
        var gray = (IBrush)shown.Editor.FindResource("OutlineHoverBrush")!;

        var first = Assert.IsAssignableFrom<ISolidColorBrush>(CurveGhosts.BrushAt(shown.Editor, 0));
        Assert.Equal(Colors.Red, first.Color);
        Assert.Equal(dimmed, first.Opacity, 3);
        Assert.Same(gray, CurveGhosts.BrushAt(shown.Editor, 1));
        Assert.Same(gray, CurveGhosts.BrushAt(shown.Editor, 2));
    }

    // The opacity of the group that holds the line of the playhead, in one Render of the editor.
    private static double PlayheadOpacityOf(EditorCurve editor)
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
            editor.Render(context);
        var playhead = group.Children.OfType<DrawingGroup>().Single(child =>
            child.Children.OfType<GeometryDrawing>().Any(drawing => (drawing.Pen?.Brush as ISolidColorBrush)?.Color == Tokens.Color("OutlineActiveBrush")));
        return playhead.Opacity;
    }

    [AvaloniaFact]
    public void IsPlayheadDimmed_OnAndOffTwice_DimsThePlayheadAndBringsItBack()
    {
        var shown = Show(CurveEdit.Identity(), CurveAxis.Time);
        shown.Editor.Playhead = 0.25;
        Assert.Equal(1, PlayheadOpacityOf(shown.Editor));

        for (var round = 0; round < 2; round++)
        {
            shown.Editor.IsPlayheadDimmed = true;
            Assert.Equal(Tokens.Get<double>("OpacityDimmed"), PlayheadOpacityOf(shown.Editor));

            shown.Editor.IsPlayheadDimmed = false;
            Assert.Equal(1, PlayheadOpacityOf(shown.Editor));
        }
    }
}
