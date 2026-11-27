// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // Every widget has a one pixel outline of OutlineThickness: a widget reads OutlineWidgetBrush, an input reads OutlineInputBrush.
    // Under the pointer the outline is the Hover brush of its role. A row and a tab have no outline.
    public class OutlineLookTests
    {
        private static Thickness Outline => Tokens.Get<Thickness>("OutlineThickness");

        private static Border Show(Control control, string part)
        {
            TestWindow.Show(control, 300, 100);
            return Parts.Find<Border>(control, part);
        }

        private static Color BorderColor(Border border) => ((ISolidColorBrush)border.BorderBrush!).Color;

        private static void AssertOutline(Border border, string brush)
        {
            Assert.Equal(Outline, border.BorderThickness);
            Assert.Equal(Tokens.Color(brush), BorderColor(border));
        }

        [AvaloniaFact]
        public void Show_AButton_HasTheWidgetOutline()
        {
            var button = new Button { Content = "Button", Width = 100 };
            var border = Show(button, "border");
            AssertOutline(border, "OutlineWidgetBrush");

            PseudoClassInput.Force(button, ":pointerover");
            AssertOutline(border, "OutlineWidgetHoverBrush");
            Assert.Equal(Tokens.Color("TextHoverBrush"), ((ISolidColorBrush)button.Foreground!).Color);
        }

        [AvaloniaFact]
        public void Show_AToggleButton_HasTheWidgetOutline_AndKeepsItWhileOn()
        {
            var toggle = new ToggleButton { Content = "Toggle", Width = 100 };
            var border = Show(toggle, "border");
            AssertOutline(border, "OutlineWidgetBrush");

            toggle.IsChecked = true;
            PseudoClassInput.Force(toggle, ":pointerover");
            AssertOutline(border, "OutlineWidgetBrush");
        }

        [AvaloniaFact]
        public void Show_AComboBox_HasTheWidgetOutlineOnItsToggle()
        {
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0, Width = 120 };
            var border = Show(combo, "border");
            AssertOutline(border, "OutlineWidgetBrush");
        }

        [AvaloniaFact]
        public void Show_ATextBox_HasTheInputOutline()
        {
            var textBox = new TextBox { Text = "Text", Width = 120 };
            var border = Show(textBox, "border");
            AssertOutline(border, "OutlineInputBrush");

            PseudoClassInput.Force(textBox, ":pointerover");
            AssertOutline(border, "OutlineInputHoverBrush");
        }

        [AvaloniaFact]
        public void Show_ADragValue_HasTheInputOutline()
        {
            var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };
            var border = Show(drag, "borderValueDisplay");
            AssertOutline(border, "OutlineInputBrush");

            PseudoClassInput.Force(drag, ":pointerover");
            AssertOutline(border, "OutlineInputHoverBrush");
        }

        [AvaloniaFact]
        public void Show_ASlider_HasTheInputOutlineOnItsTrack()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.4, Width = 160 };
            var border = Show(slider, "sliderBorder");
            AssertOutline(border, "OutlineInputBrush");
        }

        private static bool HasNoOutline(Visual root) =>
            root.GetVisualDescendants().OfType<Border>().All(border => border.BorderThickness == default || border.BorderBrush == null);

        [AvaloniaFact]
        public void Show_ARowAndATab_HaveNoOutline()
        {
            var list = new ListBox { ItemsSource = new[] { "First", "Second" }, Width = 140, Height = 80 };
            TestWindow.Show(list, 300, 200);
            var row = list.GetVisualDescendants().OfType<ListBoxItem>().First();

            var tab = new TabItem { Header = "Tab", Theme = Tokens.Theme("TabItemCMiX"), Width = 100 };
            TestWindow.Show(tab, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.True(HasNoOutline(row));
            Assert.True(HasNoOutline(tab));
        }
    }
}
