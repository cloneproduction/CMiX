// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Positioning;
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
    }
}
