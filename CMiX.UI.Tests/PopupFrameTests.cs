using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Number;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // The three frames: the PopupFrame template, the DropdownFrame of a combo box, the FlyoutPresenterPanel,
    // and the least width of a menu.
    public class PopupFrameTests
    {
        // The PopupFrame theme gives the frame its template.

        [AvaloniaFact]
        public void PopupFrame_InAWindow_PresentsItsContentInTheThemedTemplate()
        {
            var text = new TextBlock { Text = "Item" };
            var frame = new PopupFrame { Content = text };
            TestWindow.Show(frame, 400, 300);
            frame.ApplyTemplate();

            var surface = Assert.IsType<PopupSurface>(frame.GetVisualChildren().Single());
            Assert.IsType<Border>(surface.GetVisualChildren().Single());
            var presenter = frame.GetVisualDescendants().OfType<ContentPresenter>()
                .Single(p => p.Name == "PART_ContentPresenter" && p.TemplatedParent == frame);
            Assert.Same(text, presenter.Content);
        }

        private static StackPanel TitleRowOf(Control frame) =>
            frame.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "PART_Title");

        [AvaloniaFact]
        public void PopupFrame_WithATitle_ShowsTheTitleRowAboveTheContent()
        {
            var text = new TextBlock { Text = "Item" };
            var frame = new PopupFrame { Content = text, VerticalAlignment = VerticalAlignment.Top };
            PopupTitle.SetText(frame, "Panel");
            TestWindow.Show(frame, 400, 300);

            var title = TitleRowOf(frame);
            var titleText = frame.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_TitleText");
            Assert.True(title.IsVisible);
            Assert.Equal("Panel", titleText.Text);
            var gap = text.TranslatePoint(default, frame)!.Value.Y - title.TranslatePoint(default, frame)!.Value.Y;
            Assert.Equal(PopupTitle.HeightOf(frame), gap, 0.5);
        }

        [AvaloniaFact]
        public void PopupFrame_WithoutATitle_ShowsNoTitleRow()
        {
            var text = new TextBlock { Text = "Item" };
            var frame = new PopupFrame { Content = text, VerticalAlignment = VerticalAlignment.Top };
            TestWindow.Show(frame, 400, 300);

            var start = Tokens.Get<Thickness>("ShadowMargin").Top + Tokens.Get<Thickness>("OutlineThickness").Top + Tokens.Get<Thickness>("PaddingPopup").Top;
            Assert.False(TitleRowOf(frame).IsVisible);
            Assert.Equal(start, text.TranslatePoint(default, frame)!.Value.Y, 0.5);
        }

        [AvaloniaFact]
        public void DropdownFrame_WithATitle_ShowsTheTitleRow()
        {
            var frame = new DropdownFrame { Content = new TextBlock { Text = "Item" } };
            PopupTitle.SetText(frame, "Panel");
            TestWindow.Show(frame, 400, 300);

            Assert.True(TitleRowOf(frame).IsVisible);
        }

        [AvaloniaFact]
        public void PopupFlyoutTheme_InAWindow_WrapsItsContentInAPopupFrame()
        {
            var text = new TextBlock { Text = "Item" };
            var presenter = new FlyoutPresenter
            {
                Theme = Tokens.Theme("FlyoutPresenterPanel"),
                Content = text
            };
            TestWindow.Show(presenter, 400, 300);

            var frame = presenter.GetVisualDescendants().OfType<PopupFrame>().Single();
            Assert.Equal(300, presenter.Width);
            Assert.Contains(text, frame.GetVisualDescendants());
        }

        [AvaloniaFact]
        public void PopupFlyoutTheme_CentersTheFlyoutOnThePointer_WhateverItsWidth()
        {
            var presenter = new FlyoutPresenter
            {
                Theme = Tokens.Theme("FlyoutPresenterPanel"),
                Content = new TextBlock { Text = "Item" },
                Width = 420
            };
            TestWindow.Show(presenter, 400, 300);

            var frame = presenter.GetVisualDescendants().OfType<PopupFrame>().Single();
            Assert.True(frame.CentersOnPointer);
            Assert.Equal(-frame.Bounds.Width / 2, frame.PointerOffset(frame.Bounds.Size).X);
            Assert.Equal(-frame.Bounds.Height / 2, frame.PointerOffset(frame.Bounds.Size).Y);
        }

        // The dropdown panels share one frame: the same color and the same position.

        private static Border PanelOf(Popup popup) =>
            popup.Child!.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Surface");

        [AvaloniaFact]
        public void Open_AComboBoxWithButton_StartsThePanelAtItsLeftEdgeAtTheLeastWidth()
        {
            var theme = Tokens.Theme("ComboBoxWithButton");
            var combo = new ComboBox { Theme = theme, ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0, Width = 120, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(100, 40, 0, 0) };
            TestWindow.Show(combo, 900, 500);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var panel = OnScreen(PanelOf(combo.GetVisualDescendants().OfType<Popup>().Single()));
            Assert.Equal(OnScreen(combo).Left, panel.Left);
            Assert.Equal(Tokens.Get<double>("ComboBoxDropDownWidth"), panel.Width);
        }

        // Where the panel is on the screen, against the control that it hangs under.
        private static (double Left, double Width, double Top) OnScreen(Control control)
        {
            var point = control.PointToScreen(new Point(0, 0));
            return (point.X, control.Bounds.Width, point.Y);
        }

        [AvaloniaFact]
        public void Open_AComboBox_ShowsADropdownFrameAsWideAsTheComboBox()
        {
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 0, Width = 220, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(100, 40, 0, 0) };
            TestWindow.Show(combo, 900, 500);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            Assert.IsType<DropdownFrame>(popup.Child);
            Assert.Equal(220, PanelOf(popup).Bounds.Width);
            Assert.Equal(OnScreen(combo).Left, OnScreen(PanelOf(popup)).Left);
            Assert.Equal(OnScreen(combo).Top + combo.Bounds.Height + Tokens.Get<double>("SpacingStitched"), OnScreen(PanelOf(popup)).Top);
        }

        // Every menu has the same least width. The frame adds a margin of 8 on each side for the shadow.

        private const double ShadowMargin = 16;

        private static double OpenFrameWidth(string caption)
        {
            var box = new DragValue { Caption = caption, ResetCommand = new RelayCommand(() => { }) };
            new Window { Content = box, Width = 800, Height = 300 }.Show();
            Dispatcher.UIThread.RunJobs();

            box.ContextMenu!.Open(box);
            Dispatcher.UIThread.RunJobs();

            return box.ContextMenu.GetVisualDescendants().OfType<PopupFrame>().Single().Bounds.Width;
        }

        [AvaloniaFact]
        public void Open_AShortMenu_HasTheLeastWidth()
        {
            Assert.Equal(Tokens.Get<double>("PopupMinWidth") + ShadowMargin, OpenFrameWidth("X"));
        }

        [AvaloniaFact]
        public void Open_ALongRow_MakesTheMenuWider()
        {
            Assert.True(OpenFrameWidth(new string('W', 60)) > Tokens.Get<double>("PopupMinWidth") + ShadowMargin);
        }
    }
}
