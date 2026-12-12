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
    }
}
