using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls;
using CMiX.UI.Controls.String;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The expander card: open by default, a rounded card with SpacingItem under it, the header row, the colors of the levels,
    // a background set by the caller wins, the indentation, and one PanelCollapse per theme.
    public class ExpanderIndentedTests
    {
        // A panel is open when it appears.

        [AvaloniaFact]
        public void Show_AnIndentedExpander_IsOpenByDefault()
        {
            Assert.True(new ExpanderIndented().IsExpanded);
        }

        [AvaloniaFact]
        public void Show_AnExpanderInTheTheme_IsOpenByDefault()
        {
            var expander = new Expander { Header = "Peers", Content = new Border() };
            TestWindow.Show(expander, 200, 200);

            Assert.True(expander.IsExpanded);
        }

        // An ExpanderIndented is a card: rounded corners, SpacingItem under it, and the same outline
        // when it is folded and when it is open.

        private static (StackPanel stack, ExpanderIndented first, ExpanderIndented second) ShowTwoCards()
        {
            var first = new ExpanderIndented { Header = "Transform", Content = new TextBlock { Text = "first body", Height = 40 } };
            var second = new ExpanderIndented { Header = "Texture", Content = new TextBlock { Text = "second body", Height = 40 } };
            var stack = new StackPanel { Children = { first, second } };
            TestWindow.Show(stack, 400, 400);
            return (stack, first, second);
        }

        private static Border Outline(Control expander) => expander.GetVisualDescendants().OfType<Border>().First();

        [AvaloniaFact]
        public void Show_ACard_HasTheBaseRoundedCornersAndClipsItsContent()
        {
            var (_, first, _) = ShowTwoCards();
            var outline = Outline(first);

            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), outline.CornerRadius);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), RoundedClip.GetCornerRadius(outline));
            Assert.NotNull(outline.Clip);
        }

        [AvaloniaFact]
        public void Show_ACard_HasTheRowGapMarginOfTheToken()
        {
            var (_, first, _) = ShowTwoCards();

            Assert.Equal(Tokens.Get<Thickness>("MarginItem"), first.Margin);
        }

        [AvaloniaFact]
        public void Show_TwoCardsInAStack_AreRowGapApart()
        {
            var (_, first, second) = ShowTwoCards();

            var gap = second.Bounds.Top - first.Bounds.Bottom;

            Assert.Equal(Tokens.Get<double>("SpacingItem"), gap);
        }

        [AvaloniaFact]
        public void IsExpanded_FoldedAndOpen_KeepsTheRoundedOutline()
        {
            var (_, first, _) = ShowTwoCards();
            var radius = Tokens.Get<CornerRadius>("CornerRadiusAll");

            first.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(radius, Outline(first).CornerRadius);

            first.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(radius, Outline(first).CornerRadius);
            Assert.NotNull(Outline(first).Clip);
        }

        [AvaloniaFact]
        public void Margin_SetByTheApplication_Wins()
        {
            var expander = new ExpanderIndented { Header = "x", Margin = new Thickness(0) };
            TestWindow.Show(expander, 300, 200);

            Assert.Equal(new Thickness(0), expander.Margin);
        }

        [AvaloniaFact]
        public void Show_AFirstLevelCard_HasTheLevelOneBackground()
        {
            var (_, first, _) = ShowTwoCards();
            var header = first.GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder");

            var color = ((Avalonia.Media.ISolidColorBrush)header.Background!).Color;
            var level1 = Tokens.Color("PanelBackgroundLevel1Brush");

            Assert.Equal(level1, color);
        }

        [AvaloniaFact]
        public void Indentation_SetToFour_GivesTheToggleAMarginOfFour()
        {
            var expander = new ExpanderIndented { Header = "x", Indentation = 4 };
            TestWindow.Show(expander, 300, 200);

            var toggle = expander.GetVisualDescendants().OfType<ToggleButton>().First(t => t.Name == "PART_toggle");

            Assert.Equal(new Thickness(4, 0, 0, 0), toggle.Margin);
        }

        [AvaloniaFact]
        public void RowGapMargin_TheToken_IsRowGapUnderTheCard()
        {
            Assert.Equal(new Thickness(0, 0, 0, Tokens.Get<double>("SpacingItem")), Tokens.Get<Thickness>("MarginItem"));
        }

        // The header is a row of the tree: the chevron in the icon cell, the name in SemiBold, the rest band when closed.

        private static Border HeaderBorder(ExpanderIndented expander) =>
            expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

        [AvaloniaFact]
        public void Show_AHeader_IsARowOfTheMediumHeight()
        {
            var (_, first, _) = ShowTwoCards();

            Assert.Equal(Tokens.RowHeight, HeaderBorder(first).Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_AHeader_PutsTheChevronInTheIconCell()
        {
            var (_, first, _) = ShowTwoCards();
            var header = HeaderBorder(first);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();

            var left = chevron.TranslatePoint(new Point(), header)!.Value.X;

            Assert.Equal(Tokens.Get<Thickness>("RowIconMargin").Left, left);
            Assert.Equal(Tokens.Get<double>("IconSizeXS"), chevron.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_AHeader_WritesTheNameInTheNormalWeight()
        {
            var (_, first, _) = ShowTwoCards();

            var name = HeaderBorder(first).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Transform");

            Assert.Equal(FontWeight.Normal, name.FontWeight);
            Assert.Equal(Tokens.Get<double>("FontSizeMD"), name.FontSize);
        }

        [AvaloniaFact]
        public void IsExpanded_Closed_GivesTheHeaderTheRestBand()
        {
            var (_, first, _) = ShowTwoCards();

            first.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("RowRestBandBrush"), Header(first));
            Assert.Equal(Tokens.Color("TreeTextRestBrush"), ((ISolidColorBrush)HeaderToggle(first).Foreground!).Color);
        }

        [AvaloniaFact]
        public void IsExpanded_Open_GivesTheHeaderTheForegroundBrush()
        {
            var (_, first, _) = ShowTwoCards();

            Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)HeaderToggle(first).Foreground!).Color);
        }

        private static ToggleButton HeaderToggle(ExpanderIndented expander) =>
            expander.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "PART_toggle");

        [AvaloniaFact]
        public void IsExpanded_Open_GivesTheHeaderTheColorOfTheBodyAtDepthOneAndTwo()
        {
            var (outer, inner2, _) = ShowNested();

            Assert.Equal(Content(outer), Header(outer));
            Assert.Equal(Content(inner2), Header(inner2));
            Assert.NotEqual(Header(outer), Header(inner2));
        }

        // The optional parts of the header: the icon after the chevron, the hover bar in the icon colour, the summary, the count.

        private static readonly IBrush Orange = new SolidColorBrush(Colors.Orange);

        private static ExpanderIndented ShowGroup(string? iconKey, IBrush? iconBrush, string? summary, int count)
        {
            var expander = new ExpanderIndented
            {
                Header = "Filters",
                IconKey = iconKey,
                IconBrush = iconBrush,
                Summary = summary,
                Count = count,
                Content = new Border { Height = 80 }
            };
            TestWindow.Show(new StackPanel { Children = { expander } }, 400, 400);
            return expander;
        }

        private static T Part<T>(ExpanderIndented expander, string name) where T : Control =>
            expander.GetVisualDescendants().OfType<T>().First(part => part.Name == name);

        [AvaloniaFact]
        public void IconKey_Set_ShowsTheIconOfTheSmallSizeAfterTheChevronCell()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);
            var icon = Part<AppIcon>(expander, "icon");
            var iconMargin = Tokens.Get<Thickness>("RowIconMargin");
            var iconSize = Tokens.Get<double>("IconSizeXS");

            var left = icon.TranslatePoint(new Point(), HeaderBorder(expander))!.Value.X;

            Assert.True(icon.IsEffectivelyVisible);
            Assert.Equal(iconSize, icon.Bounds.Width);
            Assert.Equal(iconSize, icon.Bounds.Height);
            Assert.Equal(iconMargin.Left + iconSize + iconMargin.Right + iconMargin.Left, left);
        }

        [AvaloniaFact]
        public void IconKey_NotSet_HidesTheIconCell()
        {
            var expander = ShowGroup(null, null, null, 0);

            Assert.False(Part<Panel>(expander, "iconCell").IsVisible);
        }

        [AvaloniaFact]
        public void IconBrush_Set_IsTheForegroundOfTheIcon()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);

            Assert.Same(Orange, Part<AppIcon>(expander, "icon").Foreground);
        }

        [AvaloniaFact]
        public void IconBrush_NotSet_GivesTheIconTheForegroundBrush()
        {
            var expander = ShowGroup("Folder", null, null, 0);

            Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)Part<AppIcon>(expander, "icon").Foreground!).Color);
        }

        // The headless mouse does not reach the header, so the test sets IsPointerOver on the control and its ancestors, as the input manager does.
        private static void PointerOver(Control target)
        {
            var setter = typeof(InputElement).GetProperty(nameof(InputElement.IsPointerOver))!.GetSetMethod(nonPublic: true)!;
            foreach (var element in target.GetSelfAndVisualAncestors().OfType<InputElement>())
                setter.Invoke(element, new object[] { true });
            Dispatcher.UIThread.RunJobs();
        }

        private static Border OwnHoverBar(ExpanderIndented expander) =>
            expander.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "hoverBar" && border.TemplatedParent == expander);

        [AvaloniaFact]
        public void IconBrush_PointerOverTheHeader_ShowsTheHoverBarAtTheLeftOfTheOpenGroup()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);
            var bar = Part<Border>(expander, "hoverBar");
            Assert.Equal(0, bar.Opacity);

            PointerOver(HeaderBorder(expander));

            var left = bar.TranslatePoint(new Point(), expander)!.Value.X;
            Assert.True(bar.IsEffectivelyVisible);
            Assert.Same(Orange, bar.Background);
            Assert.Equal(Tokens.Get<double>("RowHoverBorderOpacity"), bar.Opacity);
            Assert.Equal(Tokens.Get<double>("RowLeftBorderWidth"), bar.Bounds.Width);
            Assert.Equal(0, left);
            Assert.Equal(expander.Bounds.Height, bar.Bounds.Height);
            Assert.True(bar.Bounds.Height > Tokens.RowHeight);
        }

        [AvaloniaFact]
        public void IconBrush_PointerOverTheBody_ShowsNoHoverBar()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);

            PointerOver(Part<Border>(expander, "contentBackground"));

            Assert.True(expander.IsPointerOver);
            Assert.Equal(0, Part<Border>(expander, "hoverBar").Opacity);
        }

        [AvaloniaFact]
        public void IconBrush_PointerOverTheHeaderOfANestedGroup_ShowsOnlyTheBarOfTheNestedGroup()
        {
            var inner = new ExpanderIndented { Header = "Inner", IconBrush = Orange, Content = new Border { Height = 40 } };
            var outer = new ExpanderIndented { Header = "Outer", IconBrush = Orange, Content = inner };
            TestWindow.Show(new StackPanel { Children = { outer } }, 400, 400);

            PointerOver(HeaderBorder(inner));

            Assert.True(outer.IsPointerOver);
            Assert.Equal(Tokens.Get<double>("RowHoverBorderOpacity"), OwnHoverBar(inner).Opacity);
            Assert.Equal(0, OwnHoverBar(outer).Opacity);
        }

        [AvaloniaFact]
        public void IconBrush_NotSet_ShowsNoHoverBarUnderThePointer()
        {
            var expander = ShowGroup("Folder", null, null, 0);

            PointerOver(HeaderBorder(expander));

            Assert.False(Part<Border>(expander, "hoverBar").IsVisible);
        }

        [AvaloniaFact]
        public void RowHoverBorderOpacity_TheToken_IsTheAlphaOfTheHoverBorderOfATreeRow()
        {
            Assert.Equal(0.45, Tokens.Get<double>("RowHoverBorderOpacity"));
        }

        [AvaloniaFact]
        public void Summary_Set_ShowsOnlyWhenTheGroupIsClosed()
        {
            var expander = ShowGroup(null, null, "4 filters", 0);
            var summary = Part<TextBlock>(expander, "summary");
            Assert.False(summary.IsVisible);

            expander.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();

            var right = summary.TranslatePoint(new Point(summary.Bounds.Width, 0), HeaderBorder(expander))!.Value.X;
            Assert.True(summary.IsEffectivelyVisible);
            Assert.Equal("4 filters", summary.Text);
            Assert.Equal(HeaderBorder(expander).Bounds.Width, right);
            Assert.Equal(Tokens.Get<double>("FontSizeMD"), summary.FontSize);
            Assert.Equal(FontWeight.Normal, summary.FontWeight);
            Assert.Equal(Tokens.Color("TreeTextRestBrush"), ((ISolidColorBrush)summary.Foreground!).Color);
            Assert.Equal(Tokens.Get<Thickness>("RowNamePadding").Right, summary.Padding.Right);
        }

        [AvaloniaFact]
        public void Summary_NotSet_ShowsNothingWhenClosed()
        {
            var expander = ShowGroup(null, null, null, 0);

            expander.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(Part<TextBlock>(expander, "summary").IsVisible);
        }

        [AvaloniaFact]
        public void Count_Set_ShowsTheNumberAtTheBottomRightOfTheIcon()
        {
            var expander = ShowGroup("Folder", Orange, null, 3);
            var icon = Part<AppIcon>(expander, "icon");
            var count = Part<TextOutlined>(expander, "count");
            var cell = Part<Panel>(expander, "iconCell");
            var offset = Tokens.Get<Thickness>("BadgeCountOffset");

            var iconCorner = icon.TranslatePoint(new Point(icon.Bounds.Width, icon.Bounds.Height), cell)!.Value;
            var countCorner = count.TranslatePoint(new Point(count.Bounds.Width, count.Bounds.Height), cell)!.Value;

            Assert.True(count.IsEffectivelyVisible);
            Assert.Equal("3", count.Text);
            Assert.Equal(iconCorner.X - offset.Right, countCorner.X, 3);
            Assert.Equal(iconCorner.Y - offset.Bottom, countCorner.Y, 3);
            Assert.Equal(Tokens.Get<double>("BadgeCountFontSize"), count.FontSize);
            Assert.Equal(Tokens.Get<double>("BadgeCountOutline"), count.OutlineThickness);
        }

        [AvaloniaFact]
        public void Count_Set_HasTheWeightAndTheFontFamilyOfTheHeaderText()
        {
            var expander = ShowGroup("Folder", Orange, "4 filters", 3);
            var count = Part<TextOutlined>(expander, "count");
            var summary = Part<TextBlock>(expander, "summary");

            Assert.Equal(FontWeight.Normal, count.FontWeight);
            Assert.Equal(summary.FontFamily, count.FontFamily);
        }

        [AvaloniaFact]
        public void Count_OpenAndClosed_HasTheOutlineOfTheHeaderBackground()
        {
            var expander = ShowGroup("Folder", Orange, null, 3);
            var count = Part<TextOutlined>(expander, "count");
            Assert.Same(HeaderBorder(expander).Background, count.OutlineBrush);

            expander.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();

            Assert.True(count.IsEffectivelyVisible);
            Assert.Equal(Tokens.Color("RowRestBandBrush"), ((ISolidColorBrush)count.OutlineBrush!).Color);
        }

        [AvaloniaFact]
        public void Count_Zero_HidesTheNumber()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);

            Assert.False(Part<TextOutlined>(expander, "count").IsVisible);
        }

        // Expanders on top of each other take the colors of their level: the outer one level 1, the next one level 2, and the innermost level 3.

        private static Color Level(int level) => Tokens.Color($"PanelBackgroundLevel{level}Brush");

        private static (ExpanderIndented outer, ExpanderIndented inner2, ExpanderIndented inner3) ShowNested()
        {
            var inner3 = new ExpanderIndented { Header = "3", IsExpanded = true, Content = new TextBlock { Text = "x" } };
            var inner2 = new ExpanderIndented { Header = "2", IsExpanded = true, Content = inner3 };
            var outer = new ExpanderIndented { Header = "1", IsExpanded = true, Content = inner2 };
            TestWindow.Show(outer, 400, 400);
            return (outer, inner2, inner3);
        }

        private static Color Content(ExpanderIndented expander) =>
            ((ISolidColorBrush)expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "contentBackground").Background!).Color;

        private static Color Header(ExpanderIndented expander) =>
            ((ISolidColorBrush)expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder").Background!).Color;

        [AvaloniaFact]
        public void Show_NestedExpanders_GiveTheContentTheColorOfItsLevel()
        {
            var (outer, inner2, inner3) = ShowNested();

            Assert.Equal(Level(1), Content(outer));
            Assert.Equal(Level(2), Content(inner2));
            Assert.Equal(Level(3), Content(inner3));
        }

        // A panel inside a panel is one step brighter than its parent, at every depth.
        [AvaloniaFact]
        public void Show_NestedExpanders_MakeEachLevelBrighterThanTheLevelOutside()
        {
            double Brightness(Color color) => color.R + color.G + color.B;

            Assert.True(Brightness(Level(2)) > Brightness(Level(1)));
            Assert.True(Brightness(Level(3)) > Brightness(Level(2)));
        }

        [AvaloniaFact]
        public void Show_NestedExpanders_GiveTheHeaderTheColorOfItsLevel()
        {
            var (outer, inner2, inner3) = ShowNested();

            Assert.Equal(Level(1), Header(outer));
            Assert.Equal(Level(2), Header(inner2));
            Assert.Equal(Level(3), Header(inner3));
        }

        [AvaloniaFact]
        public void Background_SetOnTheOuterExpander_IsKept()
        {
            var grey = Colors.Orange;
            var expander = new ExpanderIndented { Header = "1", IsExpanded = true, Background = new SolidColorBrush(grey), Content = new TextBlock { Text = "x" } };
            TestWindow.Show(expander, 400, 400);

            Assert.Equal(grey, Content(expander));
            Assert.Equal(grey, Header(expander));
        }

        [AvaloniaFact]
        public void Background_SetOnANestedExpander_IsKeptAtEveryDepth()
        {
            var orange = Colors.Orange;
            var inner = new ExpanderIndented { Header = "2", IsExpanded = true, Background = new SolidColorBrush(orange), Content = new TextBlock { Text = "x" } };
            var outer = new ExpanderIndented { Header = "1", IsExpanded = true, Content = inner };
            TestWindow.Show(outer, 400, 400);

            Assert.Equal(orange, Content(inner));
            Assert.Equal(orange, Header(inner));
            Assert.Equal(Level(1), Content(outer));
        }

        // The expanders open and close their content with the animation of PanelCollapse.

        private static Control ShowExpander(string kind)
        {
            Control view = kind switch
            {
                "indented" => new ExpanderIndented { Header = "Header", Content = new Border { Height = 80 } },
                "ExpanderItem" => new Expander { Theme = Tokens.Theme("ExpanderItem"), Header = "Header", Content = new Border { Height = 80 } },
                _ => new Expander { Header = "Header", Content = new Border { Height = 80 } }
            };
            TestWindow.Show(new StackPanel { Children = { view } }, 300, 400);
            return view;
        }

        public static TheoryData<string> Kinds => new() { "default", "ExpanderItem", "indented" };

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Show_AnExpanderOfEachTheme_HasOnePanelCollapse(string kind)
        {
            var view = ShowExpander(kind);

            Assert.Single(view.GetVisualDescendants().OfType<PanelCollapse>());
        }
    }
}
