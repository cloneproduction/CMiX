using System.Windows.Input;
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
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests
{
    // PanelItem is an item of a list. It reads only its own properties, and its default theme
    // is the collapsible look with a Menu button, an eye and a drag from the name.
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

        private static ToggleButton HeaderOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<ToggleButton>().Single(t => t.Name == "PART_toggle");

        private static Border DragCellOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "dragCell");

        private static TextBlock NameOf(PanelItem item) =>
            item.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == item.Title);

        private static List<MenuItem> MenuRowsOf(PanelItem item)
        {
            var menu = (MenuFlyout)ButtonWithIcon(item, "Menu").Flyout!;
            return menu.Items.OfType<MenuItem>().ToList();
        }

        [AvaloniaFact]
        public void Show_TheHeader_IsARowOfControlHeightMD()
        {
            var (_, item) = Show();

            Assert.Equal(Tokens.Get<double>("ControlHeightMD"), HeaderOf(item).Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_TheChevron_SitsInTheIconCellOfARow()
        {
            var (_, item) = Show();
            var header = HeaderOf(item);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();

            Assert.Equal(Tokens.Get<Thickness>("RowIconMargin").Left, LeftOf(chevron, header));
        }

        [AvaloniaFact]
        public void TheName_AtRestAndUnderThePointer_HasTheColourOfATreeRow()
        {
            var (window, item) = Show();
            var header = HeaderOf(item);
            window.MouseMove(new Point(390, 290));
            Dispatcher.UIThread.RunJobs();

            Assert.False(header.IsPointerOver);
            Assert.Equal(Tokens.Color("TreeTextRestBrush"), ((ISolidColorBrush)NameOf(item).Foreground!).Color);
            Assert.Equal(FontWeight.Normal, NameOf(item).FontWeight);
            Assert.Equal(Tokens.Get<double>("FontSizeMD"), NameOf(item).FontSize);

            window.MouseMove(NameOf(item).TranslatePoint(new Point(2, 2), window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.True(header.IsPointerOver);
            Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)NameOf(item).Foreground!).Color);
        }

        [AvaloniaFact]
        public void TheHeaderButtons_MenuThenEye_AreTouchingCellsAtTheRight()
        {
            var (_, item) = Show();
            var header = HeaderOf(item);
            var menu = ButtonWithIcon(item, "Menu");
            var eye = EyeOf(item);
            var cell = Tokens.Get<double>("ControlHeightMD");

            Assert.Equal(cell, menu.Bounds.Width);
            Assert.Equal(cell, eye.Bounds.Width);
            Assert.Equal(cell, eye.Bounds.Height);
            Assert.Equal(LeftOf(menu, header) + cell, LeftOf(eye, header));
            Assert.Equal(header.Bounds.Width, LeftOf(eye, header) + cell);
            Assert.Empty(item.GetVisualDescendants().OfType<AppIcon>().Where(i => i.IconKey is "Close" or "DragHandle"));
        }

        [AvaloniaFact]
        public void TheMenu_HasFourRows_BoundToTheFourCommandsAndTheParameter()
        {
            var duplicate = new RelayCommand<object?>(_ => { });
            var moveUp = new RelayCommand<object?>(_ => { });
            var moveDown = new RelayCommand<object?>(_ => { });
            var remove = new RelayCommand<object?>(_ => { });
            var item = new PanelItem
            {
                Title = "Grid",
                DuplicateCommand = duplicate,
                MoveUpCommand = moveUp,
                MoveDownCommand = moveDown,
                RemoveCommand = remove,
                CommandParameter = "the item"
            };
            var (window, _) = Show(item);

            PointerInput.Click(window, ButtonWithIcon(item, "Menu"), MouseButton.Left);
            var rows = MenuRowsOf(item);

            Assert.Equal(new[] { "Duplicate", "Move up", "Move down", "Remove" }, rows.Select(r => (string)r.Header!));
            Assert.Equal(new ICommand[] { duplicate, moveUp, moveDown, remove }, rows.Select(r => r.Command!));
            Assert.All(rows, row => Assert.Equal("the item", row.CommandParameter));
            Assert.True(rows[3].Classes.Contains("danger"));
            Assert.True(((MenuFlyout)ButtonWithIcon(item, "Menu").Flyout!).IsOpen);
        }

        [AvaloniaFact]
        public void TheNameCell_ADragHandle_SharesThePressedStateWithThePanel()
        {
            var (_, item) = Show();
            var cell = DragCellOf(item);

            Assert.True(DragHandle.GetIsEnabled(cell));

            item.DragHandleIsPressed = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(DragHandle.GetIsPressed(cell));

            DragHandle.SetIsPressed(cell, false);
            Dispatcher.UIThread.RunJobs();
            Assert.False(item.DragHandleIsPressed);
        }

        [AvaloniaFact]
        public void Click_TheName_OpensAndClosesTheCard()
        {
            var (window, item) = Show();

            PointerInput.Click(window, item.TranslatePoint(new Point(60, HeaderOf(item).Bounds.Height / 2), window)!.Value);
            Assert.True(item.IsExpanded);
            Assert.False(item.DragHandleIsPressed);

            PointerInput.Click(window, item.TranslatePoint(new Point(60, HeaderOf(item).Bounds.Height / 2), window)!.Value);
            Assert.False(item.IsExpanded);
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
        public void IsSelected_TheOutline_IsOutsideTheItemInTheBrushOfTheItem()
        {
            var (_, selected, other) = ShowTwo();
            var outline = OutlineOf(selected);
            var thickness = Tokens.Get<double>("ListTreeDropOutlineThickness");
            var offset = Tokens.Get<double>("ListTreeDropOutlineOffset");

            Assert.Equal(1.5, thickness);
            Assert.Equal(2, offset);
            Assert.Equal(new Thickness(thickness), outline.BorderThickness);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), outline.CornerRadius);
            Assert.Same(Brushes.Crimson, outline.BorderBrush);
            Assert.Equal(new Point(-offset, -offset), outline.TranslatePoint(new Point(0, 0), selected));
            Assert.Equal(selected.Bounds.Width + 2 * offset, outline.Bounds.Width);
            Assert.Equal(selected.Bounds.Height + 2 * offset, outline.Bounds.Height);
            Assert.Equal(other.Bounds.Size, selected.Bounds.Size);
            Assert.False(outline.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void IsSelected_TheMenuAndTheEye_TurnWhiteOnlyOnTheSelectedItem()
        {
            var (_, selected, other) = ShowTwo();
            Color MenuIcon(PanelItem item) => ((ISolidColorBrush)ButtonWithIcon(item, "Menu").GetVisualDescendants().OfType<AppIcon>().First().Foreground!).Color;
            Color Eye(PanelItem item) => ((ISolidColorBrush)EyeOf(item).Foreground!).Color;
            var white = Tokens.Color("ActiveForegroundBrush");

            Assert.Equal(white, MenuIcon(selected));
            Assert.Equal(white, Eye(selected));
            Assert.Equal(Tokens.Color("ForegroundBrush"), MenuIcon(other));
            Assert.Equal(Tokens.Color("ForegroundBrush"), Eye(other));
            Assert.NotEqual(white, Tokens.Color("ForegroundBrush"));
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
        public void Click_TheMenuTheEyeOrTheBody_RaisesNoHeaderClicked()
        {
            var body = new Button { Content = "body" };
            var item = new PanelItem { Title = "Grid", IsExpanded = true, Content = body };
            var clicks = HeaderClicks(item);
            var (window, _) = Show(item);

            PointerInput.Click(window, EyeOf(item), MouseButton.Left);
            PointerInput.Click(window, body, MouseButton.Left);
            PointerInput.Click(window, ButtonWithIcon(item, "Menu"), MouseButton.Left);

            Assert.Empty(clicks);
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
