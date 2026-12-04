// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups;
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
        public void Show_AToggleButton_HasTheWidgetOutlineOffAndOn()
        {
            var toggle = new ToggleButton { Content = "Toggle", Width = 100 };
            var border = Show(toggle, "border");
            AssertOutline(border, "OutlineWidgetBrush");

            toggle.IsChecked = true;
            PseudoClassInput.Force(toggle, ":pointerover");
            AssertOutline(border, "OutlineWidgetBrush");
        }

        [AvaloniaFact]
        public void Show_AToggleButtonPopupSurface_HasTheWidgetOutline()
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme("ToggleButtonPopupSurface"), Content = "Add", Width = 100 };
            var border = Show(toggle, "border");
            AssertOutline(border, "OutlineWidgetBrush");

            PseudoClassInput.Force(toggle, ":pointerover");
            AssertOutline(border, "OutlineWidgetHoverBrush");

            toggle.IsChecked = true;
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
        public void Show_ATextBoxInputUnderThePointer_HasTheInputHoverOutline()
        {
            var textBox = new TextBox { Text = "Text", Width = 120, Theme = Tokens.Theme("TextBoxInput") };
            var border = Show(textBox, "border");

            PseudoClassInput.Force(textBox, ":pointerover");
            AssertOutline(border, "OutlineInputHoverBrush");
        }

        [AvaloniaFact]
        public void Show_ATextBoxWithTheFocus_HasADarkerFillAndTheSameOutline()
        {
            var textBox = new TextBox { Text = "Text", Width = 120 };
            var border = Show(textBox, "border");
            var rest = BorderColor(border);

            textBox.Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.True(textBox.IsFocused);
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Fill(border));
            Assert.Equal(rest, BorderColor(border));
            AssertOutline(border, "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Show_TextBoxKeyGesture_HasTheLookOfATextBox()
        {
            var box = new TextBoxKeyGesture();
            TestWindow.Show(box, 300, 100);
            var frame = box.FindControl<Border>("frame")!;
            AssertOutline(frame, "OutlineInputBrush");
            Assert.Equal(Tokens.Color("SurfaceInputBrush"), Fill(frame));

            box.Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.True(box.Classes.Contains(":recording"));
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Fill(frame));
            AssertOutline(frame, "OutlineInputBrush");
        }

        [AvaloniaFact]
        public void Show_ADragValueInEditMode_HasADarkerFillAndTheInputOutline()
        {
            var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };
            TestWindow.Show(drag, 300, 100);

            drag.IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            var field = Parts.Find<TextBox>(drag, "PART_TextBox");
            Assert.True(field.IsFocused);
            var border = Parts.Find<Border>(field, "border");
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Fill(border));
            AssertOutline(border, "OutlineInputBrush");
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

        [AvaloniaTheory]
        [InlineData(null)]
        [InlineData("DragValueInlineCaption")]
        public void Show_ADragValueUnderThePointer_KeepsItsButtonsInsideTheOutline(string? theme)
        {
            var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 };
            if (theme != null)
                drag.Theme = Tokens.Theme(theme);
            var border = Show(drag, "borderValueDisplay");

            PseudoClassInput.Force(Parts.Find<Border>(drag, "mainBorder"), ":pointerover");

            AssertOutline(border, "OutlineInputHoverBrush");
            var inside = new Rect(border.Bounds.Size).Deflate(border.BorderThickness);
            foreach (var name in new[] { "SubButton", "AddButton" })
            {
                var button = Parts.Find<ButtonIcon>(drag, name);
                Assert.True(button.IsVisible);
                var origin = button.TranslatePoint(default, border)!.Value;
                var bounds = new Rect(origin, button.Bounds.Size);
                Assert.True(inside.Contains(bounds), $"{name} {bounds} covers the outline, the inside is {inside}");
                Assert.Equal(inside.Height, bounds.Height);
            }
        }

        [AvaloniaFact]
        public void Show_ASlider_HasTheInputOutlineOnItsTrack()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.4, Width = 160 };
            var border = Show(slider, "sliderBorder");
            AssertOutline(border, "OutlineInputBrush");
        }

        private static Color Fill(Border border) => (border.Background as ISolidColorBrush)?.Color ?? Colors.Transparent;

        [AvaloniaFact]
        public void Show_AButtonIcon_HasNoFillUnderThePointer()
        {
            foreach (var surface in new[] { ButtonSurface.Flat, ButtonSurface.Handle })
            {
                var button = new ButtonIcon { IconKey = "Add" };
                ButtonLook.SetSurface(button, surface);
                var border = Show(button, "border");

                PseudoClassInput.Force(button, ":pointerover");
                Assert.Equal(Colors.Transparent, Fill(border));

                PseudoClassInput.Force(button, ":pressed");
                Assert.Equal(Colors.Transparent, Fill(border));
            }
        }

        [AvaloniaFact]
        public void Show_AButtonIconWithALook_KeepsItsFillUnderThePointer()
        {
            var input = new ButtonIcon { IconKey = "Add" };
            ButtonLook.SetSurface(input, ButtonSurface.Input);
            var window = new ButtonIcon { IconKey = "Add", Theme = Tokens.Theme("ButtonWindow") };
            var looks = new[]
            {
                (input, "SurfaceInputHoverBrush", "SurfaceInputPressedBrush"),
                (window, "SurfaceRaisedHoverBrush", "SurfaceRaisedPressedBrush"),
            };
            foreach (var (button, hover, pressed) in looks)
            {
                var border = Show(button, "border");

                PseudoClassInput.Force(button, ":pointerover");
                Assert.Equal(Tokens.Color(hover), Fill(border));

                PseudoClassInput.Force(button, ":pressed");
                Assert.Equal(Tokens.Color(pressed), Fill(border));
            }
        }

        private static void AssertFlat(ButtonIcon button)
        {
            var border = Parts.Find<Border>(button, "border");
            Assert.Equal(Colors.Transparent, Fill(border));
            Assert.Equal(default, border.BorderThickness);
        }

        [AvaloniaFact]
        public void Show_AListToolbar_IsFlat()
        {
            var list = new ListBoxEditable
            {
                AddCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => { }),
                RemoveCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => { }),
                Width = 200,
            };
            TestWindow.Show(list, 300, 200);
            var buttons = list.GetVisualDescendants().OfType<ButtonIcon>().Where(button => button.IsVisible).ToList();

            Assert.NotEmpty(buttons);
            foreach (var button in buttons)
                AssertFlat(button);
        }

        [AvaloniaFact]
        public void Show_ARaisedContainer_GivesItsButtonsTheWidgetOutline()
        {
            var button = new ButtonIcon { IconKey = "Add" };
            var container = new StackPanel { Children = { button } };
            ButtonLook.SetSurface(container, ButtonSurface.Raised);
            TestWindow.Show(container, 300, 100);
            var border = Parts.Find<Border>(button, "border");

            Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), Fill(border));
            AssertOutline(border, "OutlineWidgetBrush");

            PseudoClassInput.Force(button, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceRaisedHoverBrush"), Fill(border));

            PseudoClassInput.Force(button, ":pressed");
            Assert.Equal(Tokens.Color("SurfaceRaisedPressedBrush"), Fill(border));
        }

        [AvaloniaFact]
        public void Show_ALookInARaisedContainer_WinsOverTheSurface()
        {
            var input = new ButtonIcon { IconKey = "Add" };
            ButtonLook.SetSurface(input, ButtonSurface.Input);
            var handle = new ButtonIcon { IconKey = "DragHandle" };
            ButtonLook.SetSurface(handle, ButtonSurface.Handle);
            var window = new ButtonIcon { IconKey = "Close", Theme = Tokens.Theme("ButtonWindow") };
            var container = new StackPanel { Children = { input, handle, window } };
            ButtonLook.SetSurface(container, ButtonSurface.Raised);
            TestWindow.Show(container, 300, 200);

            Assert.Equal(Tokens.Color("SurfaceInputBrush"), Fill(Parts.Find<Border>(input, "border")));
            Assert.Equal(default, Parts.Find<Border>(input, "border").BorderThickness);
            AssertFlat(handle);
            AssertFlat(window);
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

        [AvaloniaFact]
        public void Show_ASeparator_HasTheSeparatorBrush()
        {
            var separator = Tokens.Color("SeparatorBrush");

            var menu = new ContextMenu
            {
                Theme = Tokens.Theme("ContextMenuDefault"),
                ItemsSource = new[] { new MenuItem { Header = "A" }, new MenuItem { Header = "-" }, new MenuItem { Header = "B" } },
            };
            var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
            TestWindow.Show(owner, 500, 400);
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            var menuLine = menu.GetVisualDescendants().OfType<Separator>().Single(line => line.IsEffectivelyVisible);
            Assert.Equal(separator, ((ISolidColorBrush)menuLine.Background!).Color);
            menu.Close();

            var tabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "Tab" } }, Width = 200, Height = 80 };
            TestWindow.Show(tabs, 300, 100);
            var strip = (Border)Parts.Find<ItemsPresenter>(tabs, "PART_ItemsPresenter").GetVisualParent()!;
            Assert.Equal(separator, BorderColor(strip));

            var tip = new ToolTip { Content = new TipContent("Add", Footer: "List.Add") };
            TestWindow.Show(tip, 300, 200);
            var footer = tip.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "List.Add");
            Assert.Equal(separator, BorderColor((Border)footer.GetVisualParent()!));
        }
    }
}
