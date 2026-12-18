// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.KeyHints;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // The key hints of a DragValue and of a SliderCMiX: one shared list per kind and state, and the state that each control shows.
    public class ValueKeyHintsTests
    {
        public const string Slider = "slider";
        public const string Drag = "drag";

        private static string[] KeysOf(IReadOnlyList<KeyHint> hints) => hints.SelectMany(hint => hint.Keys).ToArray();

        [Fact]
        public void For_TheSameKindAndState_GivesTheSameList()
        {
            foreach (var kind in Enum.GetValues<ValueKeyHintKind>())
            {
                foreach (var state in Enum.GetValues<ValueKeyHintState>())
                    Assert.Same(ValueKeyHints.For(kind, state), ValueKeyHints.For(kind, state));
            }
        }

        [Fact]
        public void For_EveryKindAndState_GivesTheModifiersOfEachKey()
        {
            foreach (var kind in Enum.GetValues<ValueKeyHintKind>())
            {
                foreach (var state in Enum.GetValues<ValueKeyHintState>())
                {
                    foreach (var hint in ValueKeyHints.For(kind, state))
                    {
                        var key = hint.Keys[0];
                        Assert.Equal(key.Contains(ValueKeyHints.Shift), hint.Modifiers.HasFlag(KeyModifiers.Shift));
                        Assert.Equal(key.Contains(ValueKeyHints.Ctrl), hint.Modifiers.HasFlag(KeyModifiers.Control));
                    }
                }
            }
        }

        [Fact]
        public void For_ADecimal_GivesEveryGesture()
        {
            Assert.Equal(new[]
            {
                ValueKeyHints.Drag, ValueKeyHints.Shift, ValueKeyHints.Ctrl, ValueKeyHints.Click,
                ValueKeyHints.CtrlWheel, ValueKeyHints.RightClick,
            }, KeysOf(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Idle)));
            Assert.Equal(new[] { ValueKeyHints.Shift, ValueKeyHints.Ctrl, ValueKeyHints.RightClick, ValueKeyHints.Escape },
                KeysOf(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Dragging)));
        }

        [Fact]
        public void For_AnInteger_GivesNoFineGesture()
        {
            var idle = KeysOf(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Idle));
            var dragging = KeysOf(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Dragging));

            Assert.DoesNotContain(ValueKeyHints.Shift, idle);
            Assert.Contains(ValueKeyHints.Ctrl, idle);
            Assert.Contains(ValueKeyHints.Click, idle);
            Assert.DoesNotContain(ValueKeyHints.Shift, dragging);
            Assert.Contains(ValueKeyHints.Ctrl, dragging);
        }

        [Fact]
        public void For_ADecimalNotEditable_GivesNoClick()
        {
            var idle = KeysOf(ValueKeyHints.For(ValueKeyHintKind.DecimalNotEditable, ValueKeyHintState.Idle));

            Assert.DoesNotContain(ValueKeyHints.Click, idle);
            Assert.Contains(ValueKeyHints.Shift, idle);
        }

        [AvaloniaFact]
        public void Of_EachStateOfAControl_GivesItsList()
        {
            var drag = new DragValue();
            var press = ValuePress.Of(drag, (IPseudoClasses)drag.Classes);
            IReadOnlyList<KeyHint> Of() => ValueKeyHints.Of(ValueKeyHintKind.Decimal, drag, press);

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Idle), Of());

            drag.IsReadOnly = true;
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.ReadOnly), Of());

            drag.IsEditing = true;
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Editing), Of());
        }

        [Fact]
        public void For_EditingAndReadOnly_GiveTheSameListForEveryKind()
        {
            Assert.Equal(new[] { ValueKeyHints.Enter, ValueKeyHints.Escape, ValueKeyHints.Tab },
                KeysOf(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Editing)));
            Assert.Equal(new[] { ValueKeyHints.RightClick }, KeysOf(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.ReadOnly)));
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Editing), ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Editing));
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.ReadOnly), ValueKeyHints.For(ValueKeyHintKind.DecimalNotEditable, ValueKeyHintState.ReadOnly));
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void PressDragAndClick_OnTheBody_ShowTheHintsOfEachState(string kind)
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
                ValueKeyHintState? StateOf()
                {
                    Dispatcher.UIThread.RunJobs();
                    var hints = KeyHintSource.GetHints(editor);
                    return Enum.GetValues<ValueKeyHintState>().Cast<ValueKeyHintState?>()
                        .FirstOrDefault(state => ReferenceEquals(hints, ValueKeyHints.For(ValueKeyHintKind.Decimal, state!.Value)));
                }

                var states = new List<ValueKeyHintState?> { StateOf() };
                window.MouseMove(body);
                window.MouseDown(body, MouseButton.Left);
                window.MouseMove(new Point(body.X + 30, body.Y));
                states.Add(StateOf());
                window.MouseUp(new Point(body.X + 30, body.Y), MouseButton.Left);
                states.Add(StateOf());
                window.MouseMove(body);
                window.MouseDown(body, MouseButton.Left);
                window.MouseUp(body, MouseButton.Left);
                states.Add(StateOf());
                ((IEditableValue)editor).IsEditing = false;
                states.Add(StateOf());

                Assert.Equal(new ValueKeyHintState?[]
                {
                    ValueKeyHintState.Idle, ValueKeyHintState.Dragging, ValueKeyHintState.Idle, ValueKeyHintState.Editing, ValueKeyHintState.Idle,
                }, states);
            }
            finally
            {
                ValueDragSource.BeginDragHandler = saved;
            }
        }

        [AvaloniaFact]
        public void IsReadOnly_OnADragValue_ShowsTheReadOnlyHints()
        {
            var drag = new DragValue { IsInteger = true };
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Idle), KeyHintSource.GetHints(drag));

            drag.IsReadOnly = true;
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.ReadOnly), KeyHintSource.GetHints(drag));
            drag.IsReadOnly = false;

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Integer, ValueKeyHintState.Idle), KeyHintSource.GetHints(drag));
        }

        [AvaloniaFact]
        public void IsEditable_OffOnASlider_ShowsNoClick()
        {
            var slider = new SliderCMiX();
            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Idle), KeyHintSource.GetHints(slider));

            slider.IsEditable = false;

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.DecimalNotEditable, ValueKeyHintState.Idle), KeyHintSource.GetHints(slider));
        }
    }
}
