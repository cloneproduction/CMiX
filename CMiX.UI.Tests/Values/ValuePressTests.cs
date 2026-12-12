// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // The press on a SliderCMiX and on a DragValue: the same press, drag, Escape and click give the same :pressed and edit states.
    public class ValuePressTests
    {
        public const string Slider = "slider";
        public const string Drag = "drag";

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void PressDragEscapeAndClick_OnTheBody_GiveTheSameStates(string kind)
        {
            var saved = ValueDragSource.BeginDragHandler;
            ValueDragSource.BeginDragHandler = null;
            using var cursor = new CursorSpy();
            try
            {
                Control editor = new DragValue { Width = 300, Height = 30, Minimum = 0, Maximum = 10, Value = 4, LargeChange = 0.01 };
                var area = "borderValueDisplay";
                if (kind == Slider)
                {
                    editor = new SliderCMiX { Width = 300, Height = 30, Minimum = 0, Maximum = 10, Value = 4 };
                    area = "sliderBorder";
                }

                var window = TestWindow.ShowWithoutClips(editor, 400, 200);
                var border = Parts.Find<Border>(editor, area);
                var body = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
                var states = new List<string>();
                void Record(string step)
                {
                    Dispatcher.UIThread.RunJobs();
                    states.Add($"{step}: pressed {editor.Classes.Contains(":pressed")}, editing {((IEditableValue)editor).IsEditing}");
                }

                window.MouseMove(body);
                window.MouseDown(body, MouseButton.Left);
                Record("press");
                window.MouseMove(new Point(body.X + 10, body.Y));
                window.MouseMove(new Point(body.X + 30, body.Y));
                Record("drag");
                window.MouseUp(new Point(body.X + 30, body.Y), MouseButton.Left);
                Record("release");

                window.MouseMove(body);
                window.MouseDown(body, MouseButton.Left);
                window.MouseMove(new Point(body.X + 10, body.Y));
                window.MouseMove(new Point(body.X + 30, body.Y));
                window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                Record("escape");
                window.MouseUp(new Point(body.X + 30, body.Y), MouseButton.Left);
                Record("release after escape");

                window.MouseMove(body);
                window.MouseDown(body, MouseButton.Left);
                Record("click press");
                window.MouseUp(body, MouseButton.Left);
                Record("click release");

                Assert.Equal(new[]
                {
                    "press: pressed True, editing False",
                    "drag: pressed True, editing False",
                    "release: pressed False, editing False",
                    "escape: pressed False, editing False",
                    "release after escape: pressed False, editing False",
                    "click press: pressed True, editing False",
                    "click release: pressed False, editing True",
                }, states);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        private static ValuePress NewPress()
        {
            var drag = new DragValue();
            return ValuePress.Of(drag, (IPseudoClasses)drag.Classes);
        }

        [AvaloniaFact]
        public void Begin_AValue_StartsTheRunningValueFromIt()
        {
            var press = NewPress();

            press.Begin(4);

            Assert.Equal(4, press.Restore());
            Assert.Equal(5, press.Move(1, 0, 10));
        }

        [AvaloniaFact]
        public void Move_PastTheMaximumAndBack_KeepsTheRunningValueInTheRange()
        {
            var press = NewPress();
            press.Begin(8);

            Assert.Equal(10, press.Move(5, 0, 10));
            Assert.Equal(7, press.Move(-3, 0, 10));
            Assert.Equal(0, press.Move(-20, 0, 10));
        }

        [AvaloniaFact]
        public void Restore_AfterMoves_GivesTheValueAtThePress()
        {
            var press = NewPress();
            press.Begin(4);
            press.Move(3, 0, 10);
            press.Move(-1, 0, 10);

            Assert.Equal(4, press.Restore());
        }

        [AvaloniaFact]
        public void Snap_TheRunningValue_GivesTheNearestStepInTheRange()
        {
            var press = NewPress();
            press.Begin(4);
            press.Move(0.3, 0, 10);

            Assert.Equal(4.5, press.Snap(0.5, 0, 10));
            Assert.Equal(4.3, press.Move(0, 0, 10));
            Assert.Equal(10, press.Move(10, 0, 10));
            Assert.Equal(10, press.Snap(6, 0, 10));
        }
    }
}
