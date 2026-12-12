// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles
{
    // A disabled text is dimmed once: by the control that dims itself, else by the text itself.
    public class TextBlockDisabledTests
    {
        private static double Dim => Tokens.Get<double>("OpacityDisabled");

        // The opacity that the user sees: the product of the text and all its ancestors.
        private static double VisibleOpacity(Visual text)
        {
            var opacity = 1.0;
            foreach (var visual in text.GetSelfAndVisualAncestors())
                opacity *= visual.Opacity;
            return opacity;
        }

        private static void ShowDisabled(Control control)
        {
            control.IsEnabled = false;
            TestWindow.Show(new StackPanel { Children = { control } }, 300, 300);
            Dispatcher.UIThread.RunJobs();
        }

        private static TextBlock Text() => new() { Text = "Text" };

        [AvaloniaFact]
        public void Show_ATextInADisabledPanel_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new Border { Child = text });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledButton_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new Button { Content = text });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledToggleButton_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new ToggleButton { Content = text });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledRadioButton_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new RadioButton { Content = text });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledEntry_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new ContentControl { Content = text, Theme = Tokens.Theme("ContentControlEntry") });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledMenuItem_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new Menu { Items = { new MenuItem { Header = text } } });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledContextMenuItem_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new MenuItem { Header = text });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        // An entry of a list keeps its full opacity when it is disabled: its text dims itself.
        [AvaloniaFact]
        public void Show_ATextInADisabledListBoxItem_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new ListBox { Items = { new ListBoxItem { Content = text } } });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledTabItem_IsDimmedOnce()
        {
            var text = Text();
            ShowDisabled(new TabControl { Items = { new TabItem { Header = text } } });

            Assert.Equal(Dim, VisibleOpacity(text));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledExpander_IsDimmedOnce()
        {
            var header = Text();
            var content = Text();
            ShowDisabled(new Expander { Header = header, Content = content });

            Assert.Equal(Dim, VisibleOpacity(header));
            Assert.Equal(Dim, VisibleOpacity(content));
        }

        [AvaloniaFact]
        public void Show_ATextInADisabledExpanderIndented_IsDimmedOnce()
        {
            var content = Text();
            var expander = new ExpanderIndented { Header = "Header", Content = content };
            ShowDisabled(expander);

            var header = expander.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "Header");
            Assert.Equal(Dim, VisibleOpacity(header));
            Assert.Equal(Dim, VisibleOpacity(content));
        }

        [AvaloniaFact]
        public void Show_ADisabledDragValue_DimsItsTextOnce()
        {
            var drag = new DragValue { Value = 2, Caption = "Size", Width = 160, Theme = Tokens.Theme("DragValueInlineCaption") };
            ShowDisabled(drag);

            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(drag, "valueDisplay")));
            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(drag, "captionDisplay")));
        }

        [AvaloniaFact]
        public void Show_ADisabledSlider_DimsItsTextOnce()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5, Caption = "Speed", Width = 160 };
            ShowDisabled(slider);

            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "valueDisplay")));
            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "sliderName")));
        }

        [AvaloniaFact]
        public void Show_ADisabledTextBoxKeyGesture_DimsItsTextOnce()
        {
            var gesture = new TextBoxKeyGesture { Width = 160 };
            ShowDisabled(gesture);

            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(gesture, "gestureText")));
        }

        // A read-only value keeps its frame at full opacity and dims its text: a modulated value keeps this look.
        [AvaloniaFact]
        public void Show_AReadOnlyDragValue_DimsTheTextAndNotTheFrame()
        {
            var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160, IsReadOnly = true };
            TestWindow.Show(drag, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, VisibleOpacity(Parts.Find<Control>(drag, "borderValueDisplay")));
            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(drag, "valueDisplay")));
        }

        [AvaloniaFact]
        public void Show_AReadOnlySlider_DimsTheTextAndNotTheFrame()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5, Caption = "Speed", Width = 160, IsReadOnly = true };
            TestWindow.Show(slider, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, VisibleOpacity(Parts.Find<Control>(slider, "sliderSurface")));
            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "valueDisplay")));
            Assert.Equal(Dim, VisibleOpacity(Parts.Find<TextBlock>(slider, "sliderName")));
        }
    }
}
