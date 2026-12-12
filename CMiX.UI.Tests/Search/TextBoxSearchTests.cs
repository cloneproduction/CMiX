using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Search;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Search
{
    // The clear button of a search field (TextBoxSearch.ShowsClear): inside the field at its right, with no background, only while the field
    // holds text. A click empties the field and keeps the focus in it. Without ShowsClear the field has no clear button.
    public class TextBoxSearchTests
    {
        private static (Window Window, TextBoxSearch Box) Show(bool showsClear, string text = "")
        {
            var box = new TextBoxSearch { Width = 200, ShowsClear = showsClear, Text = text, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var window = TestWindow.Show(box, 400, 200);
            window.UpdateLayout();
            return (window, box);
        }

        private static TextBox InputOf(TextBoxSearch box) => box.GetVisualDescendants().OfType<TextBox>().First();

        private static TextBlock PlaceholderOf(TextBoxSearch box) => box.GetVisualDescendants().OfType<TextBlock>().First(part => part.Name == "placeholder");

        private static Rect BoundsIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        [AvaloniaFact]
        public void Show_WithoutTheFocus_ShowsThePlaceholder()
        {
            var box = new TextBoxSearch { Width = 200, PlaceholderText = "Search" };
            TestWindow.Show(box, 400, 200);

            Assert.Equal("Search", PlaceholderOf(box).Text);
            Assert.True(PlaceholderOf(box).IsVisible);
        }

        [AvaloniaFact]
        public void Focus_TheField_HidesThePlaceholderAndLeavingShowsItAgain()
        {
            var box = new TextBoxSearch { Width = 200, PlaceholderText = "Search" };
            var other = new Button();
            TestWindow.Show(new StackPanel { Children = { box, other } }, 400, 200);

            InputOf(box).Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.False(PlaceholderOf(box).IsVisible);

            other.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(PlaceholderOf(box).IsVisible);
        }

        [AvaloniaFact]
        public void Show_WithShowsClearAndAText_PutsTheButtonInsideTheFieldAtItsRight()
        {
            var (window, box) = Show(true, "Echo");

            var field = BoundsIn(window, box);
            var clear = BoundsIn(window, box.ClearButton!);

            Assert.True(box.ClearButton!.IsVisible);
            Assert.InRange(clear.Left, field.Center.X, field.Right);
            Assert.InRange(clear.Right, field.Right - 1, field.Right + 0.5);
            Assert.Equal(field.Center.Y, clear.Center.Y, 0.51);
        }

        // The button shows when the text comes. It must not make the field higher, or what is under the field moves down.
        [AvaloniaFact]
        public void Type_WithShowsClear_KeepsTheHeightOfTheField()
        {
            var (window, box) = Show(true);
            var height = Tokens.Get<double>("ControlHeightMD");
            Assert.Equal(height, box.Bounds.Height, 0.01);

            box.Text = "Echo";
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var clear = box.GetVisualDescendants().OfType<Button>().First(button => button.Name == TextBoxSearch.ClearPartName);
            Assert.True(clear.IsVisible);
            Assert.Equal(height, box.Bounds.Height, 0.01);
            Assert.True(clear.Bounds.Height <= height + 0.01, "clear: " + clear.Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_WithShowsClear_GivesTheButtonNoBackground()
        {
            var (_, box) = Show(true, "Echo");

            var border = box.ClearButton!.GetVisualDescendants().OfType<Border>().First(part => part.Name == "border");

            Assert.True(border.Background is null || border.Background is ISolidColorBrush { Color.A: 0 }, "the clear button has a background");
        }

        [AvaloniaFact]
        public void Type_WithShowsClear_ShowsTheButtonOnlyWhileTheFieldHoldsText()
        {
            var (_, box) = Show(true);
            Assert.False(box.ClearButton!.IsVisible);

            box.Text = "Echo";
            Dispatcher.UIThread.RunJobs();
            Assert.True(box.ClearButton!.IsVisible);

            box.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            Assert.False(box.ClearButton!.IsVisible);
        }

        [AvaloniaFact]
        public void Click_TheClearButton_EmptiesTheFieldAndKeepsTheFocusInIt()
        {
            var (window, box) = Show(true, "Echo");
            box.FocusInput();
            Dispatcher.UIThread.RunJobs();
            var clear = BoundsIn(window, box.ClearButton!);

            PointerInput.Click(window, clear.Center);

            Assert.Equal(string.Empty, box.Text);
            Assert.True(InputOf(box).IsFocused);
            Assert.False(box.ClearButton!.Focusable);
        }

        [AvaloniaFact]
        public void Show_AReadOnlyField_DisablesTheClearButton()
        {
            var (_, box) = Show(true, "Echo");

            box.IsReadOnly = true;
            Dispatcher.UIThread.RunJobs();

            Assert.False(box.ClearButton!.IsEffectivelyEnabled);
        }

        // The field is 200 wide. The text ends PaddingControlTight before the outline.
        [AvaloniaFact]
        public void Show_WithoutShowsClear_HasNoClearButtonAndNoRoomForIt()
        {
            var (window, box) = Show(false, "Echo");

            Assert.Null(box.ClearButton);
            Assert.Empty(box.GetVisualDescendants().OfType<Button>());
            Assert.Equal(195, BoundsIn(window, TextOf(box)).Right);
        }

        [AvaloniaFact]
        public void Show_WithShowsClear_KeepsTheTextBeforeTheButton()
        {
            var (window, box) = Show(true, "Echo");

            Assert.True(BoundsIn(window, TextOf(box)).Right <= BoundsIn(window, box.ClearButton!).Left);
        }

        private static TextPresenter TextOf(TextBoxSearch box) => box.GetVisualDescendants().OfType<TextPresenter>().First();

        // The text and the placeholder start at the same place, with or without the clear button.
        [AvaloniaTheory]
        [InlineData(false, "")]
        [InlineData(false, "Echo")]
        [InlineData(true, "")]
        [InlineData(true, "Echo")]
        public void Show_ATextOrAPlaceholder_StartsAfterTheMagnifier(bool showsClear, string text)
        {
            var (window, box) = Show(showsClear, text);
            var placeholder = box.GetVisualDescendants().OfType<TextBlock>().First(part => part.Name == "placeholder");

            Assert.Equal(29, BoundsIn(window, TextOf(box)).Left);
            Assert.Equal(29, BoundsIn(window, placeholder).Left);
        }

        [AvaloniaFact]
        public void Show_TheMagnifier_IsAtTheLeftOfTheField()
        {
            var (window, box) = Show(true, "Echo");
            var icon = box.GetVisualDescendants().OfType<Control>().First(part => part.Name == "PART_SearchIcon");

            var size = Tokens.Get<double>("IconSize");
            var left = Tokens.Get<Thickness>("IconCellMargin").Left;
            var top = (Tokens.Get<double>("ControlHeightMD") - size) / 2;

            Assert.Equal(new Rect(left, top, size, size), BoundsIn(window, icon));
        }

        [AvaloniaFact]
        public void Show_WithShowsClearAndAText_PutsTheButtonAtTheRightOfTheField()
        {
            var (window, box) = Show(true, "Echo");

            Assert.Equal(new Rect(177, 1, 22, 22), BoundsIn(window, box.ClearButton!));
        }

        [AvaloniaFact]
        public void Show_TheMagnifierAndTheClearButton_SitInTheSharedSquareCell()
        {
            var (_, box) = Show(true, "Echo");
            var icon = box.GetVisualDescendants().OfType<Control>().First(part => part.Name == "PART_SearchIcon");

            Assert.Same(Tokens.Theme("PanelSquareCell"), ((Panel)icon.Parent!).Theme);
            Assert.Same(Tokens.Theme("PanelSquareCell"), ((Panel)box.ClearButton!.Parent!).Theme);
        }

        [AvaloniaFact]
        public void MouseMove_OverTheClearButton_KeepsTheHoverOfTheFrame()
        {
            var (window, box) = Show(true, "Echo");
            var frame = InputOf(box).GetVisualDescendants().OfType<Border>().First(part => part.Name == "border");

            window.MouseMove(BoundsIn(window, box.ClearButton!).Center);
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(":pointerover", box.ClearButton!.Classes);
            Assert.Contains(":pointerover", frame.Classes);
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ((ISolidColorBrush)frame.Background!).Color);
        }

        // The button keeps its room while it is hidden.
        [AvaloniaFact]
        public void Type_WithShowsClear_DoesNotMoveTheText()
        {
            var (window, box) = Show(true);
            var before = BoundsIn(window, TextOf(box));

            box.Text = "Echo";
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.True(box.ClearButton!.IsVisible);
            var after = BoundsIn(window, TextOf(box));
            Assert.Equal(before.Left, after.Left);
            Assert.Equal(before.Right, after.Right);
        }
    }
}
