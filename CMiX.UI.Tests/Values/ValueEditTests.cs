// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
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
    // The edit mode of a SliderCMiX and of a DragValue: the same click, the same keys and the same rule for a read-only value.
    public class ValueEditTests
    {
        public const string Slider = "slider";
        public const string Drag = "drag";

        private sealed class Scene : IDisposable
        {
            private readonly Func<object?, IValueDrag?>? _saved = ValueDragSource.BeginDragHandler;
            private readonly CursorSpy _cursor = new();

            public Control Editor { get; }
            public StyledProperty<double> ValueProperty { get; } = DragValue.ValueProperty;
            public Window Window { get; private set; } = null!;
            public Point Body { get; private set; }

            public Scene(string kind)
            {
                ValueDragSource.BeginDragHandler = null;
                Editor = new DragValue { Width = 300, Height = 30, Minimum = 0, Maximum = 10, Value = 4 };
                if (kind == Slider)
                {
                    Editor = new SliderCMiX { Width = 300, Height = 30, Minimum = 0, Maximum = 10, Value = 4 };
                    ValueProperty = RangeBase.ValueProperty;
                }
            }

            public bool IsEditing => ((IEditableValue)Editor).IsEditing;

            public double Value => Editor.GetValue(ValueProperty);

            public void Show() => ShowIn(Editor);

            public void ShowIn(Control content)
            {
                Window = TestWindow.ShowWithoutClips(content, 400, 200);
                var area = "borderValueDisplay";
                if (Editor is SliderCMiX)
                    area = "sliderBorder";

                var border = Parts.Find<Border>(Editor, area);
                Body = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), Window)!.Value;
            }

            public void Click()
            {
                Window.MouseMove(Body);
                Window.MouseDown(Body, MouseButton.Left);
                Window.MouseUp(Body, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
            }

            public void Type(string text) => Parts.Find<TextBox>(Editor, "PART_TextBox").Text = text;

            public void Press(Key key)
            {
                Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
                Dispatcher.UIThread.RunJobs();
            }

            public void Dispose()
            {
                ValueDragSource.BeginDragHandler = _saved;
                _cursor.Dispose();
            }
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Click_OnTheBody_EntersTheEditMode(string kind)
        {
            using var scene = new Scene(kind);
            scene.Show();

            scene.Click();

            Assert.True(scene.IsEditing);
            Assert.True(Parts.Find<NumericInput>(scene.Editor, "numericInput").IsVisible);
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Click_OnAReadOnlyValue_DoesNotEnterTheEditMode(string kind)
        {
            using var scene = new Scene(kind);
            scene.Editor.SetValue(ReadOnlyProperty(scene.Editor), true);
            scene.Show();

            scene.Click();

            Assert.False(scene.IsEditing);
        }

        private static AvaloniaProperty ReadOnlyProperty(Control editor)
        {
            if (editor is SliderCMiX)
                return SliderCMiX.IsReadOnlyProperty;

            return DragValue.IsReadOnlyProperty;
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Enter_AfterATypedValue_CommitsTheValue(string kind)
        {
            using var scene = new Scene(kind);
            scene.Show();
            scene.Click();

            scene.Type("7");
            scene.Press(Key.Enter);

            Assert.False(scene.IsEditing);
            Assert.Equal(7, scene.Value);
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Escape_AfterATypedValue_KeepsTheValue(string kind)
        {
            using var scene = new Scene(kind);
            scene.Show();
            scene.Click();

            scene.Type("7");
            scene.Press(Key.Escape);

            Assert.False(scene.IsEditing);
            Assert.Equal(4, scene.Value);
        }

        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Tab_InALoop_CommitsAndEditsTheNextEditor(string kind)
        {
            using var scene = new Scene(kind);
            var next = new DragValue { Width = 300, Height = 30, Minimum = 0, Maximum = 10, Value = 2 };
            var loop = new StackPanel { Children = { scene.Editor, next } };
            EditCycle.SetIsLoop(loop, true);
            scene.ShowIn(loop);
            scene.Click();

            scene.Type("7");
            scene.Press(Key.Tab);

            Assert.False(scene.IsEditing);
            Assert.Equal(7, scene.Value);
            Assert.True(next.IsEditing);
        }

        // The editor sits in the template of an owner, with a template binding of Value. A typed value does not hide that binding.
        [AvaloniaTheory]
        [InlineData(Slider)]
        [InlineData(Drag)]
        public void Enter_InAValueThatATemplateDrives_KeepsFollowingTheOwner(string kind)
        {
            using var scene = new Scene(kind);
            var owner = new DragValue { Minimum = 0, Maximum = 10, Value = 4 };
            scene.Editor.ClearValue(scene.ValueProperty);
            scene.Editor.Bind(scene.ValueProperty, owner.GetObservable(DragValue.ValueProperty), BindingPriority.Template);
            scene.Show();
            scene.Click();

            scene.Type("7");
            scene.Press(Key.Enter);
            Assert.Equal(7, scene.Value);

            owner.SetCurrentValue(DragValue.ValueProperty, 2);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, scene.Value);
        }
    }
}
