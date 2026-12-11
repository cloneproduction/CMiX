using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.ColorMath;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes
{
    // The surface controls read the SurfaceRaised brushes, the value fields and the sliders the SurfaceInput brushes: the rest color,
    // HoverRules.Fill of it under the pointer and HoverRules.Pressed of it while pressed. A control that is on and a selected entry lie on
    // the muted accent, with ActiveForegroundBrush text.
    public class StateTokensTests
    {
        [AvaloniaFact]
        public void Tokens_TheStateBrushes_FollowTheHoverRules()
        {
            var raised = Tokens.Get<Color>("SurfaceRaised");
            Assert.Equal(raised, Tokens.Color("SurfaceRaisedBrush"));
            Assert.Equal(HoverRules.Fill(raised), Tokens.Color("SurfaceRaisedHoverBrush"));
            Assert.Equal(HoverRules.Pressed(raised), Tokens.Color("SurfaceRaisedPressedBrush"));
            Assert.Equal(Tokens.Get<Color>("EntryHover"), Tokens.Color("EntryHoverBrush"));
        }

        private static (Control control, Border border) Show(Control control, string part)
        {
            TestWindow.Show(control, 300, 100);
            return (control, Parts.Find<Border>(control, part));
        }

        private static Color Background(Border border) => ((ISolidColorBrush)border.Background!).Color;

        [AvaloniaFact]
        public void Hover_AButton_GoesThroughTheThreeSteps()
        {
            var (button, border) = Show(new Button { Content = "Button", Width = 100 }, "border");
            Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), Background(border));

            PseudoClassInput.Force(button, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceRaisedHoverBrush"), Background(border));

            PseudoClassInput.Force(button, ":pressed");
            Assert.Equal(Tokens.Color("SurfaceRaisedPressedBrush"), Background(border));
        }

        [AvaloniaFact]
        public void AToggleButton_GoesThroughTheThreeSteps_WhileOff()
        {
            var (toggle, border) = Show(new ToggleButton { Content = "Toggle", Width = 100 }, "border");
            Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), Background(border));

            PseudoClassInput.Force(toggle, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceRaisedHoverBrush"), Background(border));
        }

        [AvaloniaFact]
        public void ADragValue_StartsAtIdle_AndGoesOneStepUpUnderThePointer()
        {
            var (drag, border) = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 }, "borderValueDisplay");
            Assert.Equal(Tokens.Color("SurfaceInputBrush"), Background(border));

            PseudoClassInput.Force(drag, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), Background(border));

            PseudoClassInput.Force(drag, ":pressed");
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Background(border));
        }

        [AvaloniaFact]
        public void Press_AnyControl_IsDarkerThanIdle()
        {
            var idle = Tokens.Color("SurfaceRaisedBrush");
            var pressed = Tokens.Color("SurfaceRaisedPressedBrush");

            Assert.True(pressed.R < idle.R);
        }

        // A pressed control must show on the window and on every panel: its grey is not the grey of a surface.
        [AvaloniaTheory]
        [InlineData("SurfaceWindowBrush")]
        [InlineData("SurfaceSideBrush")]
        [InlineData("SurfacePanelBrush")]
        [InlineData("SurfaceCardBrush")]
        [InlineData("SurfaceToolbarBrush")]
        public void Press_AControl_IsNotTheGreyOfASurface(string surface)
        {
            Assert.NotEqual(Tokens.Color(surface), Tokens.Color("SurfaceRaisedPressedBrush"));
        }

        // The thumb of a scroll bar is OutlineWidget at rest. A thumb that is dragged stays lit.
        [AvaloniaFact]
        public void AScrollThumb_ThatIsPressed_IsNotAtItsIdleGrey()
        {
            var viewer = new ScrollViewer { Width = 100, Height = 60, Content = new Border { Height = 400 } };
            TestWindow.Show(viewer, 300, 100);
            var thumb = viewer.GetVisualDescendants().OfType<Thumb>().First(part => part.Name == "thumb" && part.IsEffectivelyVisible);
            var idle = ((ISolidColorBrush)thumb.Background!).Color;

            PseudoClassInput.Set(thumb, ":pressed");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("OutlineWidgetHoverBrush"), ((ISolidColorBrush)thumb.Background!).Color);
            Assert.NotEqual(idle, ((ISolidColorBrush)thumb.Background!).Color);
        }

        [AvaloniaFact]
        public void ADragValue_IsPressed_WhileTheMouseButtonIsDown()
        {
            using var spy = new CursorSpy();
            var drag = new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
            var window = TestWindow.ShowWithoutClips(drag, 300, 100);
            var border = Parts.Find<Border>(drag, "borderValueDisplay");
            var at = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

            window.MouseMove(at);
            window.MouseDown(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(":pressed", drag.Classes);
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Background(border));

            window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(":pressed", drag.Classes);
        }

        private static Button Side(Control drag, string name) =>
            drag.GetVisualDescendants().OfType<Button>().First(button => button.Name == name);

        [AvaloniaTheory]
        [InlineData("SubButton")]
        [InlineData("AddButton")]
        public void TheSideButtons_AreHidden_WhenTheDragValueIsNeitherHoveredNorPressed(string name)
        {
            var (drag, _) = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 }, "borderValueDisplay");

            Assert.False(Side(drag, name).IsVisible);
        }

        [AvaloniaTheory]
        [InlineData("SubButton")]
        [InlineData("AddButton")]
        public void TheSideButtons_Show_UnderThePointer(string name)
        {
            var (drag, _) = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 }, "borderValueDisplay");

            foreach (var part in drag.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "mainBorder"))
                PseudoClassInput.Set(part, ":pointerover");
            Dispatcher.UIThread.RunJobs();

            Assert.True(Side(drag, name).IsVisible);
        }

        [AvaloniaTheory]
        [InlineData("SubButton")]
        [InlineData("AddButton")]
        public void WhileTheDragValueIsPressed_TheSideButtonsStayVisible_AndAreAsDarkAsTheRest(string name)
        {
            var (drag, border) = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 }, "borderValueDisplay");

            PseudoClassInput.Set(drag, ":pressed");
            Dispatcher.UIThread.RunJobs();

            var button = Side(drag, name);
            Assert.True(button.IsVisible);
            var buttonBorder = button.GetVisualDescendants().OfType<Border>().First(part => part.Name == "border");
            Assert.Equal(Background(border), Background(buttonBorder));
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), Background(buttonBorder));
        }

        // A button lies on SurfaceRaised and a value field or a slider on SurfaceInput: pressed, each is the Pressed step of its surface.
        [AvaloniaFact]
        public void Press_AButtonADragValueOrASlider_GivesThePressedStepOfItsSurface()
        {
            var (button, buttonBorder) = Show(new Button { Content = "Button", Width = 100 }, "border");
            PseudoClassInput.Force(button, ":pressed");

            var (drag, dragBorder) = Show(new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 160 }, "borderValueDisplay");
            PseudoClassInput.Force(drag, ":pressed");

            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.4, Width = 160 };
            TestWindow.Show(slider, 300, 100);
            PseudoClassInput.Set(slider, ":pressed");
            Dispatcher.UIThread.RunJobs();
            var surface = slider.GetVisualDescendants().OfType<Border>().First(part => part.Name == "sliderSurface");

            var pressed = Tokens.Color("SurfaceInputPressedBrush");
            Assert.Equal(Tokens.Color("SurfaceRaisedPressedBrush"), Background(buttonBorder));
            Assert.Equal(pressed, Background(dragBorder));
            Assert.Equal(pressed, Background(surface));
        }

        // A control that is on lies on SurfaceOnBrush and an entry that is selected on SurfaceSelectedBrush, under the pointer too.
        // Their text is ActiveForegroundBrush, so it can be read on the fill.

        private static Color TextColorOf(Control control) =>
            ((ISolidColorBrush)control.GetVisualDescendants().OfType<TextBlock>().First().Foreground!).Color;

        private static Color FillOf(Control control, string part) =>
            ((ISolidColorBrush)control.GetVisualDescendants().OfType<Border>().First(border => border.Name == part).Background!).Color;

        [AvaloniaTheory]
        [InlineData("SurfaceOnBrush")]
        [InlineData("SurfaceOpenBrush")]
        public void TheActiveText_OnTheFillOfAnOnState_CanBeRead(string fill)
        {
            Assert.True(ColorMix.Contrast(Tokens.Color("ActiveForegroundBrush"), Tokens.Color(fill)) >= 4.5);
        }

        [AvaloniaFact]
        public void Check_AToggleButton_MakesItsTextTheActiveText()
        {
            var toggle = new ToggleButton { Content = "Toggle", Width = 100 };
            TestWindow.Show(toggle, 300, 200);
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextColorOf(toggle));

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextColorOf(toggle));
            Assert.Equal(Tokens.Color("SurfaceOnBrush"), FillOf(toggle, "border"));
        }

        [AvaloniaFact]
        public void Hover_AnOnToggle_KeepsTheOnSurface()
        {
            var toggle = new ToggleButton { Content = "Toggle", Width = 100, IsChecked = true };
            TestWindow.Show(toggle, 300, 200);

            PseudoClassInput.Force(toggle, ":pointerover");

            Assert.Equal(Tokens.Color("SurfaceOnBrush"), FillOf(toggle, "border"));
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextColorOf(toggle));
        }

        [AvaloniaFact]
        public void Check_ARadioButton_MakesItsTextTheActiveText()
        {
            var radio = new RadioButton { Content = "Radio", Width = 100 };
            TestWindow.Show(radio, 300, 200);
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextColorOf(radio));

            radio.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextColorOf(radio));

            PseudoClassInput.Force(radio, ":pointerover");
            Assert.Equal(Tokens.Color("SurfaceOnBrush"), FillOf(radio, "radioButtonBorder"));
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAList_MakesItsTextTheActiveText()
        {
            var list = new ListBox { ItemsSource = new[] { "First", "Second" }, Width = 140, Height = 80 };
            TestWindow.Show(list, 300, 200);
            list.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            var entries = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();

            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextColorOf(entries[0]));
            Assert.Equal(Tokens.Color("TextQuietBrush"), TextColorOf(entries[1]));

            PseudoClassInput.Force(entries[0], ":pointerover");
            Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), FillOf(entries[0], "root"));
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAComboBox_MakesItsTextTheActiveText()
        {
            var item = new ComboBoxItem { Content = "Item", Width = 140 };
            TestWindow.Show(item, 300, 200);
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextColorOf(item));

            item.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), TextColorOf(item));

            PseudoClassInput.Force(item, ":pointerover");
            Assert.Equal(Tokens.Color("EntrySelectedHoverBrush"), FillOf(item, "root"));
        }

        // The header of an expander is a toggle that is checked while the expander is open. It is not on the accent: its text does not change.
        [AvaloniaFact]
        public void Open_AnExpander_KeepsTheTextOfItsHeader()
        {
            var expander = new Expander { Header = "Header", Content = "Content", IsExpanded = true, Width = 200 };
            TestWindow.Show(expander, 300, 200);

            var header = expander.GetVisualDescendants().OfType<ToggleButton>().First();

            Assert.True(header.IsChecked);
            Assert.Equal(Tokens.Color("ForegroundBrush"), TextColorOf(header));
        }
    }
}
