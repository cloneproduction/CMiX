// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The tabs read the surface roles: a tab and its tab control SurfaceCard, the strip of the icon tabs SurfacePanel,
    // the main tab control SurfaceRaised.
    public class TabLookTests
    {
        private static Color Fill(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

        // The tabs name no theme: they take the theme of the type TabItem.
        private static (TabControl tabs, TabItem first, TabItem second) Show(TabControl tabs) =>
            Show(tabs, new TabItem { Header = "A" }, new TabItem { Header = "B" });

        private static (TabControl tabs, TabItem first, TabItem second) Show(TabControl tabs, string itemTheme) =>
            Show(tabs, new TabItem { Theme = Tokens.Theme(itemTheme), Header = "A" }, new TabItem { Theme = Tokens.Theme(itemTheme), Header = "B" });

        private static (TabControl tabs, TabItem first, TabItem second) Show(TabControl tabs, TabItem first, TabItem second)
        {
            tabs.Width = 300;
            tabs.Height = 120;
            tabs.Items.Add(first);
            tabs.Items.Add(second);
            TestWindow.Show(tabs, 400, 200);
            var items = tabs.GetVisualDescendants().OfType<TabItem>().ToList();
            return (tabs, items[0], items[1]);
        }

        [AvaloniaFact]
        public void Show_ATabControl_FillsTheTabsAndTheControlWithSurfaceCard()
        {
            var (tabs, selected, other) = Show(new TabControl());
            var card = Tokens.Color("SurfaceCardBrush");

            Assert.Equal(card, Fill(tabs.Background));
            Assert.Equal(card, Fill(Parts.Find<Border>(selected, "innerBorder").Background));
            Assert.Equal(card, Fill(Parts.Find<Border>(other, "innerBorder").Background));
        }

        [AvaloniaFact]
        public void Show_TheSelectedTab_HasTheLineOfOutlineWidgetHover()
        {
            var (_, selected, _) = Show(new TabControl());

            Assert.Equal(Tokens.Color("OutlineWidgetHoverBrush"), Fill(Parts.Find<Border>(selected, "innerBorder").BorderBrush));
        }

        [AvaloniaFact]
        public void Show_AVerticalTabControl_FillsTheStripAndTheIconTabsWithSurfacePanel()
        {
            var (tabs, _, other) = Show(new TabControl { Theme = Tokens.Theme("TabControlVertical") }, "TabItemHorizontal");
            var panel = Tokens.Color("SurfacePanelBrush");

            Assert.Equal(panel, Fill(tabs.Background));
            Assert.Equal(panel, Fill(Parts.Find<Border>(other, "mainBorder").Background));
        }

        [AvaloniaFact]
        public void Show_AVerticalTabControlWithTheClassText_FillsThePageWithSurfacePanelAndRoundCorners()
        {
            var tabs = new TabControl { Theme = Tokens.Theme("TabControlVertical") };
            tabs.Classes.Add("text");
            Show(tabs);

            var page = Parts.Find<BorderPositioned>(tabs, "ContentPanel");

            Assert.Equal(Tokens.Color("SurfacePanelBrush"), Fill(page.Background));
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), page.CornerRadius);
            Assert.Equal(Colors.Transparent, Fill(Parts.Find<Border>(tabs, "strip").Background));
        }

        [AvaloniaFact]
        public void Show_AVerticalTabControlWithoutTheClassText_KeepsThePageTransparent()
        {
            var (tabs, _, _) = Show(new TabControl { Theme = Tokens.Theme("TabControlVertical") }, "TabItemHorizontal");

            Assert.Equal(Colors.Transparent, Fill(Parts.Find<BorderPositioned>(tabs, "ContentPanel").Background));
        }

        [AvaloniaFact]
        public void Show_TheMainTabControl_FillsTheControlWithSurfaceRaised()
        {
            var (tabs, _, _) = Show(new TabControl { Theme = Tokens.Theme("TabControlMain") }, "TabItemHorizontal");

            Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), Fill(tabs.Background));
        }
    }
}
