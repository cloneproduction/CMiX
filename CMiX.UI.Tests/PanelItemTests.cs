using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using CMiX.UI.Panels;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // PanelItem is an item of a list. It reads only its own properties, and its default theme
    // is the collapsible look with an eye, a close button and a drag handle.
    public class PanelItemTests
    {
        private static (Window window, PanelItem item) Show(PanelItem? item = null)
        {
            item ??= new PanelItem { Title = "Grid", Content = new TextBlock { Text = "body" } };
            return (TestWindow.Show(new StackPanel { Children = { item } }, 400, 300), item);
        }

        private static Expander ExpanderOf(PanelItem item) => item.GetVisualDescendants().OfType<Expander>().Single();

        private static Button ButtonWithIcon(PanelItem item, string iconKey) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey == iconKey).GetVisualAncestors().OfType<Button>().First();

        private static ToggleButton EyeOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IconKey is "Visible" or "NotVisible")
                .GetVisualAncestors().OfType<ToggleButton>().First();

        private static double LeftOf(Control control, Control relativeTo) => control.TranslatePoint(new Point(0, 0), relativeTo)!.Value.X;

        [AvaloniaFact]
        public void Show_ATitle_ShowsItInTheHeader()
        {
            var (_, item) = Show();

            Assert.Contains(item.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Grid");
        }

        [AvaloniaFact]
        public void IsExpanded_OnAndOff_ShowsAndHidesTheBody()
        {
            var (_, item) = Show();
            bool BodyIsVisible() => item.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "body" && t.IsEffectivelyVisible);

            Assert.False(BodyIsVisible());

            item.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(BodyIsVisible());
        }

        [AvaloniaFact]
        public void TheExpander_AndThePanel_FollowEachOther()
        {
            var (_, item) = Show();

            ExpanderOf(item).IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(item.IsExpanded);

            item.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(ExpanderOf(item).IsExpanded);
        }

        [AvaloniaFact]
        public void TheEye_FollowsIsChecked_AndWritesIt()
        {
            var (window, item) = Show();
            var eye = EyeOf(item);

            item.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(eye.IsChecked);

            PointerInput.Click(window, eye, MouseButton.Left);
            Assert.False(item.IsChecked);
        }

        [AvaloniaFact]
        public void CloseButton_Click_RunsTheCommandWithItsParameter()
        {
            object? received = null;
            var item = new PanelItem
            {
                Title = "Grid",
                CloseCommand = new RelayCommand<object?>(p => received = p),
                CloseCommandParameter = "the item"
            };
            var (window, _) = Show(item);

            PointerInput.Click(window, ButtonWithIcon(item, "Close"), MouseButton.Left);

            Assert.Equal("the item", received);
        }

        [AvaloniaFact]
        public void DragHandle_Press_SharesThePressedStateWithThePanel()
        {
            var (_, item) = Show();
            var handle = ButtonWithIcon(item, "DragHandle");

            item.DragHandleIsPressed = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(DragHandle.GetIsPressed(handle));

            DragHandle.SetIsPressed(handle, false);
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.DragHandleIsPressed);
        }

        [AvaloniaFact]
        public void TheHeaderButtons_AreInTheOldOrder_EyeThenCloseThenHandle()
        {
            var (_, item) = Show();

            var eye = LeftOf(EyeOf(item), item);
            var close = LeftOf(ButtonWithIcon(item, "Close"), item);
            var handle = LeftOf(ButtonWithIcon(item, "DragHandle"), item);

            Assert.True(eye < close && close < handle, $"eye {eye}, close {close}, handle {handle}");
        }

        private static ToggleButton HeaderOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<ToggleButton>().Single(t => t.Name == "PART_toggle");

        private static TextBlock NameOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == item.Title);

        [AvaloniaFact]
        public void TheHeader_HasTheChildrenOfBefore_ChevronTitleEyeCloseHandle()
        {
            var (_, item) = Show();
            var header = HeaderOf(item);
            var row = Assert.IsType<DockPanel>(header.Content);
            var buttons = Assert.IsType<StackPanelIcons>(row.Children[0]);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();

            Assert.Equal(2, row.Children.Count);
            Assert.Same(NameOf(item), row.Children[1]);
            Assert.Equal(new Control[] { EyeOf(item), ButtonWithIcon(item, "Close"), ButtonWithIcon(item, "DragHandle") }, buttons.Children);
            Assert.Equal(3, header.GetVisualDescendants().OfType<Button>().Count());
            var lefts = new Control[] { chevron, NameOf(item), EyeOf(item), ButtonWithIcon(item, "Close"), ButtonWithIcon(item, "DragHandle") }
                .Select(control => LeftOf(control, header)).ToList();
            Assert.Equal(lefts.OrderBy(left => left), lefts);
            Assert.Equal(lefts.Count, lefts.Distinct().Count());
        }

        private static Border OutlineOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_SelectedOutline");

        private static (Window window, PanelItem selected, PanelItem other) ShowTwo()
        {
            var selected = new PanelItem { Title = "Blur", OutlineBrush = Brushes.Crimson, IsSelected = true };
            var other = new PanelItem { Title = "Grid", OutlineBrush = Brushes.Crimson };
            var window = TestWindow.Show(new StackPanel { Margin = new Thickness(10), Children = { selected, other } }, 400, 300);
            return (window, selected, other);
        }

        [AvaloniaFact]
        public void IsSelected_OnOneItem_ShowsTheOutlineOnlyOnThatItem()
        {
            var (_, selected, other) = ShowTwo();

            Assert.True(OutlineOf(selected).IsEffectivelyVisible);
            Assert.False(OutlineOf(other).IsVisible);

            other.IsSelected = true;
            selected.IsSelected = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(OutlineOf(selected).IsVisible);
            Assert.True(OutlineOf(other).IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void IsSelected_TheOutline_IsInsideTheItemAtItsEdgeInTheBrushOfTheItem()
        {
            var (_, selected, other) = ShowTwo();
            var outline = OutlineOf(selected);
            var thickness = Tokens.Get<double>("ListTreeDropOutlineThickness");

            Assert.Equal(1.5, thickness);
            Assert.Equal(new Thickness(thickness), outline.BorderThickness);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), outline.CornerRadius);
            Assert.Same(Brushes.Crimson, outline.BorderBrush);
            Assert.Equal(new Thickness(0), outline.Margin);
            Assert.Equal(new Point(0, 0), outline.TranslatePoint(new Point(0, 0), selected));
            Assert.Equal(new Point(selected.Bounds.Width, selected.Bounds.Height), outline.TranslatePoint(new Point(outline.Bounds.Width, outline.Bounds.Height), selected));
            Assert.Equal(other.Bounds.Size, selected.Bounds.Size);
            Assert.False(outline.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void IsSelected_TheEye_KeepsTheColourOfAnItemThatIsNotSelected()
        {
            var (_, selected, other) = ShowTwo();
            Color Eye(PanelItem item) => ((ISolidColorBrush)EyeOf(item).Foreground!).Color;

            Assert.Equal(Eye(other), Eye(selected));
        }

        private static List<object?> HeaderClicks(params PanelItem[] items)
        {
            var sources = new List<object?>();
            foreach (var item in items)
            {
                item.HeaderClicked += (_, e) =>
                {
                    if (ReferenceEquals(e.Source, item))
                        sources.Add(item.Title);
                };
            }
            return sources;
        }

        [AvaloniaFact]
        public void Click_TheName_RaisesHeaderClickedAndOpensTheCard()
        {
            var item = new PanelItem { Title = "Grid" };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, NameOf(item).TranslatePoint(new Point(2, 2), window)!.Value);

            Assert.Equal(new object?[] { "Grid" }, clicks);
            Assert.True(item.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheEyeTheCloseTheHandleOrTheBody_RaisesNoHeaderClicked()
        {
            var body = new Button { Content = "body" };
            var item = new PanelItem { Title = "Grid", IsExpanded = true, Content = body };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, EyeOf(item), MouseButton.Left);
            PointerInput.Click(window, ButtonWithIcon(item, "Close"), MouseButton.Left);
            PointerInput.Click(window, ButtonWithIcon(item, "DragHandle"), MouseButton.Left);
            PointerInput.Click(window, body, MouseButton.Left);

            Assert.Empty(clicks);
            Assert.True(item.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheNameOfAnItemInTheBody_RaisesHeaderClickedOnlyFromThatItem()
        {
            var inner = new PanelItem { Title = "Inner" };
            var outer = new PanelItem { Title = "Outer", IsExpanded = true, Content = inner };
            var clicks = HeaderClicks(inner, outer);
            var (window, _) = Show(outer);

            PointerInput.Click(window, NameOf(inner).TranslatePoint(new Point(2, 2), window)!.Value);

            Assert.Equal(new object?[] { "Inner" }, clicks);
        }

        [AvaloniaFact]
        public void PanelBackground_NotSet_ShowsTheThemeBackground()
        {
            var (_, item) = Show();
            var theme = Tokens.Color("Grey300Brush");

            Assert.Equal(theme, ((ISolidColorBrush)ExpanderOf(item).Background!).Color);
        }

        [AvaloniaFact]
        public void PanelBackground_Set_ReplacesTheThemeBackground()
        {
            var (_, item) = Show();

            item.PanelBackground = Brushes.Crimson;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Colors.Crimson, ((ISolidColorBrush)ExpanderOf(item).Background!).Color);
        }

        [AvaloniaFact]
        public void IsHovered_PointerInAndOut_FollowsThePointer()
        {
            var (window, item) = Show();
            var inside = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;

            window.MouseMove(inside);
            Dispatcher.UIThread.RunJobs();
            Assert.True(item.IsHovered);

            window.MouseMove(new Point(390, 290));
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.IsHovered);
        }
    }
}
