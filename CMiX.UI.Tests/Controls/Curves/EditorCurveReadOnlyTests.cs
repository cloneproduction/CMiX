// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Curves
{
    // A read-only curve editor draws the curve and takes no press, no drag, no key, no menu and no focus.
    public class EditorCurveReadOnlyTests
    {
        private const double EditorWidth = 300;

        private sealed record Shown(Window Window, EditorCurve Editor, CurveEdit Curve);

        // The curve has a selected point in the middle. The editor has a reset command, so it has a menu.
        private static Shown ShowEditable()
        {
            var curve = CurveEdit.Identity();
            curve.Add(0.5f, 0.5f);
            var editor = new EditorCurve
            {
                Curve = curve,
                Width = EditorWidth,
                ResetCommand = new RelayCommand(() => { }),
            };
            var card = new StackPanel();
            card.Children.Add(editor);
            var window = TestWindow.Show(new Border { Padding = new Thickness(20), Child = card }, 340, 400);
            TestWindow.Render();
            return new Shown(window, editor, curve);
        }

        private static Shown ShowReadOnly()
        {
            var shown = ShowEditable();
            shown.Editor.IsReadOnly = true;
            TestWindow.Render();
            return shown;
        }

        private static Point At(Shown shown, double x, double y)
        {
            var size = shown.Editor.Bounds.Size;
            return shown.Editor.TranslatePoint(new Point(x * size.Width, size.Height - y * size.Height), shown.Window)!.Value;
        }

        private static void DragMiddlePoint(Shown shown)
        {
            var start = At(shown, 0.5, 0.5);
            var end = At(shown, 0.75, 0.75);
            shown.Window.MouseMove(start);
            shown.Window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            shown.Window.MouseMove(At(shown, 0.6, 0.6), RawInputModifiers.LeftMouseButton);
            shown.Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            shown.Window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        private static void RightClick(Shown shown, Point at)
        {
            shown.Window.MouseMove(at);
            shown.Window.MouseDown(at, MouseButton.Right);
            shown.Window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Drag_APointOfAReadOnlyGraph_KeepsTheCurve()
        {
            var shown = ShowReadOnly();

            DragMiddlePoint(shown);

            Assert.Equal(new CurvePoint(0.5f, 0.5f, CurvePointShape.Smooth, 0f), shown.Curve.Points[1]);
        }

        [AvaloniaFact]
        public void Press_OnEmptySpaceOfAReadOnlyGraph_AddsNoPoint()
        {
            var shown = ShowReadOnly();

            PointerInput.Click(shown.Window, At(shown, 0.25, 0.75));

            Assert.Equal(3, shown.Curve.Points.Count);
        }

        [AvaloniaFact]
        public void Drag_APointOfAnEditableGraph_MovesIt()
        {
            var shown = ShowEditable();

            DragMiddlePoint(shown);

            Assert.Equal(0.75f, shown.Curve.Points[1].X, 0.01f);
            Assert.Equal(0.75f, shown.Curve.Points[1].Y, 0.01f);
        }

        [AvaloniaFact]
        public void RightPress_OnAReadOnlyGraph_OpensNoMenu()
        {
            var shown = ShowReadOnly();
            Assert.True(ContextMenuOpener.HasMenu(shown.Editor));

            RightClick(shown, At(shown, 0.25, 0.75));
            ContextMenuInput.Request(shown.Editor);

            Assert.Null(shown.Editor.ContextMenu);
        }

        [AvaloniaFact]
        public void RightPress_OnAnEditableGraph_OpensTheMenu()
        {
            var shown = ShowEditable();

            RightClick(shown, At(shown, 0.25, 0.75));

            Assert.True(shown.Editor.ContextMenu!.IsOpen);
            shown.Editor.ContextMenu.Close();
        }

        [AvaloniaFact]
        public void Key_RemoveOnAReadOnlyGraph_DoesNothing()
        {
            var shown = ShowReadOnly();
            shown.Curve.Select(1);
            var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Delete, KeyModifiers = KeyModifiers.None };

            shown.Editor.RaiseEvent(args);
            Dispatcher.UIThread.RunJobs();

            Assert.False(args.Handled);
            Assert.Equal(3, shown.Curve.Points.Count);
        }

        [AvaloniaFact]
        public void Measure_AReadOnlyTimeGraph_IsAQuarterOfItsWidth()
        {
            var shown = ShowEditable();
            shown.Editor.Axis = CurveAxis.Time;
            shown.Editor.IsReadOnly = true;
            TestWindow.Render();

            Assert.Equal(EditorWidth / 4, shown.Editor.Bounds.Height, 0.5);
        }

        [AvaloniaFact]
        public void Measure_AnEditableTimeGraph_IsHalfOfItsWidth()
        {
            var shown = ShowEditable();
            shown.Editor.Axis = CurveAxis.Time;
            TestWindow.Render();

            Assert.Equal(EditorWidth / 2, shown.Editor.Bounds.Height, 0.5);
        }

        [AvaloniaFact]
        public void Measure_AReadOnlyValueGraph_IsSquare()
        {
            var shown = ShowReadOnly();

            Assert.Equal(EditorWidth, shown.Editor.Bounds.Height, 0.5);
        }

        [AvaloniaFact]
        public void Focus_AReadOnlyGraph_TakesNoFocus()
        {
            var shown = ShowReadOnly();

            PointerInput.Click(shown.Window, At(shown, 0.5, 0.5));
            shown.Editor.Focus();

            Assert.False(shown.Editor.Focusable);
            Assert.False(shown.Editor.IsFocused);
        }
    }
}
