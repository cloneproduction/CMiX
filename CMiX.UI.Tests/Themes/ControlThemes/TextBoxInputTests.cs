// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // TextBoxInput is the look of every text field: the frame BorderInput, a brighter fill and outline under the pointer,
    // a darker fill and the same outline with the focus, no accent. The field of TextBoxSearch has this look.
    public class TextBoxInputTests
    {
        private static TextBox ShowInput()
        {
            var textBox = new TextBox { Text = "Text", Width = 160, Theme = Tokens.Theme("TextBoxInput") };
            TestWindow.Show(textBox, 300, 100);
            return textBox;
        }

        private static TextBox ShowSearchField()
        {
            var box = new TextBoxSearch { Width = 160 };
            TestWindow.Show(box, 300, 100);
            return box.GetVisualDescendants().OfType<TextBox>().First();
        }

        private static Color Fill(TextBox textBox) => ((ISolidColorBrush)Parts.Find<Border>(textBox, "border").Background!).Color;

        private static Color Outline(TextBox textBox) => ((ISolidColorBrush)Parts.Find<Border>(textBox, "border").BorderBrush!).Color;

        // The pointer leaves the field and every part of its template.
        private static void Leave(TextBox textBox)
        {
            foreach (var part in textBox.GetSelfAndVisualDescendants().OfType<Control>())
                PseudoClassInput.Set(part, ":pointerover", false);
            Dispatcher.UIThread.RunJobs();
        }

        private static void Focus(TextBox textBox)
        {
            textBox.Focus();
            Dispatcher.UIThread.RunJobs();
        }

        private static void AssertLook(TextBox textBox, string fill, string outline)
        {
            Assert.Equal(Tokens.Color(fill), Fill(textBox));
            Assert.Equal(Tokens.Color(outline), Outline(textBox));
        }

        [AvaloniaFact]
        public void Show_AtRest_HasTheFillAndOutlineOfAnInput()
        {
            AssertLook(ShowInput(), "SurfaceInputBrush", "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Show_UnderThePointer_HasTheHoverFillAndOutlineOfAnInput()
        {
            var textBox = ShowInput();
            PseudoClassInput.Force(textBox, ":pointerover");
            AssertLook(textBox, "SurfaceInputHoverBrush", "OutlineInputHoverBrush");
        }

        [AvaloniaFact]
        public void Show_WithTheFocus_HasADarkerFillAndTheSameOutline()
        {
            var textBox = ShowInput();
            Focus(textBox);
            Assert.True(textBox.IsFocused);
            AssertLook(textBox, "SurfaceInputPressedBrush", "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Show_APlainTextBox_HasTheLookOfTextBoxInput()
        {
            var textBox = new TextBox { Text = "Text", Width = 160 };
            TestWindow.Show(textBox, 300, 100);
            AssertLook(textBox, "SurfaceInputBrush", "OutlineInputBrush");

            PseudoClassInput.Force(textBox, ":pointerover");
            AssertLook(textBox, "SurfaceInputHoverBrush", "OutlineInputHoverBrush");

            Leave(textBox);
            Focus(textBox);
            Assert.True(textBox.IsFocused);
            AssertLook(textBox, "SurfaceInputPressedBrush", "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Focus_APlainTextBoxWithAPlaceholder_HidesItAndLeavingShowsItAgain()
        {
            var textBox = new TextBox { Watermark = "Name", Width = 160 };
            var other = new Button();
            TestWindow.Show(new StackPanel { Children = { textBox, other } }, 300, 100);
            var placeholder = Parts.Find<TextBlock>(textBox, "placeholder");
            Assert.Equal("Name", placeholder.Text);
            Assert.True(placeholder.IsVisible);

            Focus(textBox);
            Assert.True(textBox.IsFocused);
            Assert.False(placeholder.IsVisible);

            other.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(placeholder.IsVisible);
        }

        [AvaloniaFact]
        public void Show_ATextBoxIP_IsOneTextBoxWithTheLookOfTextBoxInput()
        {
            var ip = new TextBoxIP { IPAddress = "192.168.1.10", Width = 160 };
            TestWindow.Show(ip, 300, 100);
            var textBox = Assert.Single(ip.GetVisualDescendants().OfType<TextBox>());
            Assert.Equal("192.168.1.10", textBox.Text);
            AssertLook(textBox, "SurfaceInputBrush", "OutlineInputBrush");

            PseudoClassInput.Force(textBox, ":pointerover");
            AssertLook(textBox, "SurfaceInputHoverBrush", "OutlineInputHoverBrush");

            Leave(textBox);
            Focus(textBox);
            Assert.True(textBox.IsFocused);
            AssertLook(textBox, "SurfaceInputPressedBrush", "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Show_TheFieldOfATextBoxSearch_HasTheLookOfTextBoxInput()
        {
            var search = ShowSearchField();
            AssertLook(search, "SurfaceInputBrush", "OutlineInputBrush");

            PseudoClassInput.Force(search, ":pointerover");
            AssertLook(search, "SurfaceInputHoverBrush", "OutlineInputHoverBrush");

            Leave(search);
            Focus(search);
            Assert.True(search.IsFocused);
            AssertLook(search, "SurfaceInputPressedBrush", "OutlineInputBrush");
        }
    }
}
