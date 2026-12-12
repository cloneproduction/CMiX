using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The tabs: the icon tabs are lit when selected or under the pointer and dim at rest,
    // and the content area of a tab control is transparent.
    public class TabItemTests
    {
        // A strip of icon tabs follows the rule of the icon toggles: dim at rest, lit under the pointer and while selected.

        private static (TabItem first, TabItem second) Show()
        {
            var theme = Tokens.Theme("TabItemHorizontal");
            var tabs = new TabControl();
            tabs.Items.Add(new TabItem { Theme = theme, Header = "A" });
            tabs.Items.Add(new TabItem { Theme = theme, Header = "B" });
            TestWindow.Show(tabs, 300, 200);
            var items = tabs.GetVisualDescendants().OfType<TabItem>().ToList();
            return (items[0], items[1]);
        }

        private static double IconOpacity(TabItem item) => Parts.Find<ContentPresenter>(item, "PART_ContentPresenter").Opacity;

        [AvaloniaFact]
        public void Select_ATab_LightsItAndDimsTheOthers()
        {
            var (first, second) = Show();

            Assert.Equal(Tokens.Get<double>("OpacityIconAction"), IconOpacity(first));
            Assert.Equal(Tokens.Get<double>("OpacityIconIdle"), IconOpacity(second));
        }

        [AvaloniaFact]
        public void Hover_ADimTab_LightsIt()
        {
            var (_, second) = Show();

            PseudoClassInput.Force(second, ":pointerover");

            Assert.Equal(1.0, IconOpacity(second));
        }

        // An icon tab centers its icon. The icon needs no margin.

        private static Rect IconBounds()
        {
            var icon = new CMiX.UI.Controls.Parts.AppIcon { IconKey = "Settings", Size = Tokens.Get<double>("IconSize") };
            var tabs = new TabControl();
            tabs.Items.Add(new TabItem { Theme = Tokens.Theme("TabItemHorizontal"), Header = icon });
            TestWindow.Show(tabs, 300, 200);
            var item = tabs.GetVisualDescendants().OfType<TabItem>().Single();
            return new Rect(icon.TranslatePoint(default, item)!.Value, icon.Bounds.Size);
        }

        [AvaloniaFact]
        public void Show_AnIconTab_CentersTheIcon()
        {
            var tab = Tokens.Get<double>("ControlHeightMD");
            var size = Tokens.Get<double>("IconSize");
            var offset = (tab - size) / 2;

            Assert.Equal(new Rect(offset, offset, size, size), IconBounds());
        }

        // The content area of a tab control lets the surface behind it show through, so the cards on it stand out.

        [AvaloniaFact]
        public void Show_TheDefaultTabControl_HasATransparentContentArea()
        {
            var tabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "one", Content = new TextBlock { Text = "page" } } } };
            TestWindow.Show(tabs, 300, 200);

            var content = tabs.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "contentPanel");

            Assert.Equal(0, ((ISolidColorBrush)content.Background!).Color.A);
        }

        // The page of a vertical tab control scrolls with the wheel, also over a gap between two of its children.

        [AvaloniaFact]
        public void Wheel_OverAGapOfATallPage_ScrollsThePage()
        {
            var page = new StackPanel { Spacing = 20 };
            for (var i = 0; i < 6; i++)
                page.Children.Add(new Border { Height = 100, Background = Brushes.Gray });
            var tabs = new TabControl { Theme = Tokens.Theme("TabControlVertical") };
            tabs.Items.Add(new TabItem { Theme = Tokens.Theme("TabItemHorizontal"), Header = "A", Content = page });
            var window = TestWindow.Show(tabs, 300, 200);
            TestWindow.Render();
            var scroller = tabs.GetVisualDescendants().OfType<ScrollViewer>().Single();
            var first = (Border)page.Children[0];
            var gap = first.TranslatePoint(new Point(first.Bounds.Width / 2, first.Bounds.Height + 10), window)!.Value;

            PointerInput.Wheel(window, gap, new Vector(0, -1), RawInputModifiers.None);

            Assert.True(scroller.Offset.Y > 0);
        }

        // A text tab is a box with a content panel: its text is a text part at the edge of the box.
        [AvaloniaFact]
        public void Show_ATextTab_StartsItsTextAtPaddingContentAndSpacingContent()
        {
            var tabs = new TabControl { Theme = Tokens.Theme("TabControlVertical"), Classes = { "text" } };
            tabs.Items.Add(new TabItem { Header = "Interface", Content = new Border() });
            TestWindow.Show(tabs, 400, 200);
            var tab = tabs.GetVisualDescendants().OfType<TabItem>().Single();
            var text = tab.GetVisualDescendants().OfType<TextBlock>().Single();
            var textStart = text.TranslatePoint(new Point(text.Padding.Left, 0), tab)!.Value.X;

            Assert.Same(Tokens.Theme("TabItemText"), tab.Theme ?? tabs.ItemContainerTheme);
            Assert.Equal(Tokens.Get<Thickness>("PaddingText"), text.Padding);
            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent"), textStart, 3);
        }
    }
}
