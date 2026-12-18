// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // BorderInput is the frame of every input field. The frame of a TextBox gets the darker fill from the class pressed,
    // because the frame inside the template never gets :focus-within.
    public class BorderInputTests
    {
        private static TextBox Show()
        {
            var textBox = new TextBox { Text = "Text", Width = 160 };
            TestWindow.Show(textBox, 300, 100);
            return textBox;
        }

        private static BorderPositioned Frame(TextBox textBox) => Parts.Find<BorderPositioned>(textBox, "border");

        private static Color Fill(TextBox textBox) => ((ISolidColorBrush)Frame(textBox).Background!).Color;

        private static Color Outline(TextBox textBox) => ((ISolidColorBrush)Frame(textBox).BorderBrush!).Color;

        private static void Focus(TextBox textBox)
        {
            textBox.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(textBox.IsFocused);
        }

        [AvaloniaFact]
        public void Show_AtRest_HasTheInputFillAndOutline()
        {
            var textBox = Show();
            Assert.Same(Tokens.Theme("BorderInput"), Frame(textBox).Theme);
            Assert.Equal(Tokens.Color("SurfaceInputBrush"), Fill(textBox));
            Assert.Equal(Tokens.Color("OutlineInputBrush"), Outline(textBox));
        }

        [AvaloniaFact]
        public void Show_UnderThePointer_HasTheHoverFillAndOutline()
        {
            var textBox = Show();
            PseudoClassInput.Force(textBox, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), Fill(textBox));
            Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), Outline(textBox));
        }

        [AvaloniaFact]
        public void Show_WithTheFocus_HasThePressedFill()
        {
            var textBox = Show();
            Focus(textBox);
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Fill(textBox));
            Assert.Equal(Tokens.Color("OutlineInputBrush"), Outline(textBox));
        }

        [AvaloniaFact]
        public void Show_WithTheFocusUnderThePointer_KeepsThePressedFill()
        {
            var textBox = Show();
            Focus(textBox);
            PseudoClassInput.Force(textBox, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Fill(textBox));
            Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), Outline(textBox));
        }

        [AvaloniaFact]
        public void Show_Disabled_HasTheDisabledOpacity()
        {
            var textBox = Show();
            textBox.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), Frame(textBox).Opacity);
        }

        [AvaloniaFact]
        public void Focus_ATextBox_GivesTheFrameTheClassPressedAndNotFocusWithin()
        {
            var textBox = Show();
            Focus(textBox);
            Assert.Contains(":focus-within", textBox.Classes);
            Assert.Contains("pressed", Frame(textBox).Classes);
            Assert.DoesNotContain(":focus-within", Frame(textBox).Classes);
        }

        [AvaloniaFact]
        public void Show_ATextBoxKeyGestureUnderThePointer_HasTheHoverFillAndOutline()
        {
            var gesture = new TextBoxKeyGesture { Width = 160 };
            TestWindow.Show(gesture, 300, 100);
            var frame = Parts.Find<BorderPositioned>(gesture, "frame");
            PseudoClassInput.Force(gesture, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ((ISolidColorBrush)frame.Background!).Color);
            Assert.Equal(Tokens.Color("OutlineInputHoverBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
        }

        [AvaloniaFact]
        public void Show_AButtonInInnerRightContent_PutsItInsideTheFrame()
        {
            var button = new ButtonIcon { IconKey = "Close" };
            var textBox = new TextBox { Text = "Text", Width = 160, InnerRightContent = button };
            TestWindow.Show(textBox, 300, 100);
            var frame = Frame(textBox);
            var place = new Rect(button.TranslatePoint(default, frame)!.Value, button.Bounds.Size);
            Assert.True(new Rect(frame.Bounds.Size).Deflate(Tokens.Get<Thickness>("OutlineThickness")).Contains(place), $"The button is at {place}.");
        }

        [AvaloniaFact]
        public void MouseMove_OverAButtonInInnerRightContent_KeepsTheHoverOfTheFrame()
        {
            var button = new ButtonIcon { IconKey = "Close" };
            var textBox = new TextBox { Text = "Text", Width = 160, InnerRightContent = button };
            var window = TestWindow.ShowWithoutClips(textBox, 300, 100);
            var at = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;

            window.MouseMove(at);
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(":pointerover", button.Classes);
            Assert.Contains("pointerover", Frame(textBox).Classes);
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), Fill(textBox));
        }

        // The text is at the edge of the box: PaddingContent and SpacingContent from the outer edge. The inner content takes no room when a TextBox has none.
        [AvaloniaFact]
        public void Show_WithNoInnerContent_KeepsTheTextAtItsPlace()
        {
            var textBox = Show();
            var text = textBox.GetVisualDescendants().OfType<TextPresenter>().First();
            var left = Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent");
            Assert.Equal(new Point(left, 44), text.TranslatePoint(default, textBox));
        }

        private static BorderPositioned ShowDragValue(DragValue drag)
        {
            TestWindow.Show(drag, 300, 100);
            return Parts.Find<BorderPositioned>(drag, "borderValueDisplay");
        }

        private static DragValue NewDragValue() => new() { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };

        [AvaloniaFact]
        public void Show_ADragValue_HasTheBorderInputTheme()
        {
            var frame = ShowDragValue(NewDragValue());
            Assert.Same(Tokens.Theme("BorderInput"), frame.Theme);
            Assert.Equal(Tokens.Color("SurfaceInputBrush"), ((ISolidColorBrush)frame.Background!).Color);
        }

        [AvaloniaFact]
        public void Show_AReadOnlyDragValue_DoesNotDimTheFrame()
        {
            var drag = NewDragValue();
            drag.IsReadOnly = true;
            var frame = ShowDragValue(drag);
            Assert.False(frame.IsEffectivelyEnabled);
            Assert.Equal(1, frame.Opacity);
        }

        [AvaloniaFact]
        public void Show_ADisabledDragValue_DimsTheFrame()
        {
            var drag = NewDragValue();
            drag.IsEnabled = false;
            var frame = ShowDragValue(drag);
            Assert.Equal(Tokens.Get<double>("OpacityDisabled"), frame.Opacity);
        }

        [AvaloniaFact]
        public void Show_EveryInputField_HasTheHeightOfAValueField()
        {
            var height = Tokens.Get<double>("ControlHeightMD");
            Control[] fields =
            [
                new TextBox { Text = "Text", Width = 160 },
                new TextBoxSearch { Width = 160 },
                NewDragValue(),
                new TextBoxKeyGesture { Width = 160 },
            ];

            foreach (var field in fields)
            {
                field.VerticalAlignment = VerticalAlignment.Top;
                TestWindow.Show(field, 300, 100);
                Assert.Equal(height, field.Bounds.Height);
            }
        }

        // The same style as the BPM field of PanelTempo: a style wins over the theme BorderInput, also under the pointer.
        [AvaloniaFact]
        public void Show_ASharedDragValueUnderThePointer_KeepsTheAccentOutline()
        {
            var drag = NewDragValue();
            drag.Classes.Add("shared");
            var window = new Window { Content = drag, Width = 300, Height = 100 };
            window.Styles.Add(new Style(x => x.OfType<DragValue>().Class("shared").Template().OfType<BorderPositioned>().Name("borderValueDisplay"))
            {
                Setters = { new Setter(Border.BorderBrushProperty, Tokens.Brush("AccentBrush")) },
            });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var frame = Parts.Find<BorderPositioned>(drag, "borderValueDisplay");
            Assert.Equal(Tokens.Color("AccentBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);

            PseudoClassInput.Force(drag, ":pointerover");
            Assert.Equal(Tokens.Color("AccentBrush"), ((ISolidColorBrush)frame.BorderBrush!).Color);
        }
    }
}
