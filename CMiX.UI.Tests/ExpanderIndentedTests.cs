using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls;
using CMiX.UI.Controls.String;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Rows;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The expander card: open by default, a rounded card with no margin of its own, the header row, the colors of the levels,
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

        // An ExpanderIndented is a card with no margin of its own: a column of the header and the content, each with the corners of its place.

        private static (StackPanel stack, ExpanderIndented first, ExpanderIndented second) ShowTwoCards()
        {
            var first = new ExpanderIndented { Header = "Transform", Content = new TextBlock { Text = "first body", Height = 40 } };
            var second = new ExpanderIndented { Header = "Texture", Content = new TextBlock { Text = "second body", Height = 40 } };
            var stack = new StackPanel { Children = { first, second } };
            TestWindow.Show(stack, 400, 400);
            return (stack, first, second);
        }

        private static BorderPositioned Part(Control expander, string name) =>
            expander.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == name);

        [AvaloniaFact]
        public void Show_AnOpenCard_HasTheHeaderAtTheTopAndTheContentAtTheBottom()
        {
            var (_, first, _) = ShowTwoCards();
            var radius = Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;

            Assert.Equal(new CornerRadius(radius, radius, 0, 0), Part(first, "mainBorder").CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, radius, radius), Part(first, "contentBackground").CornerRadius);
            Assert.Equal(new Thickness(0), Part(first, "mainBorder").BorderThickness);
            Assert.Equal(new Thickness(0), Part(first, "contentBackground").BorderThickness);
        }

        [AvaloniaFact]
        public void Show_TwoCardsInAStackWithoutSpacing_HaveNoGap()
        {
            var (_, first, second) = ShowTwoCards();

            var gap = second.Bounds.Top - first.Bounds.Bottom;

            Assert.Equal(0, gap);
        }

        [AvaloniaFact]
        public void IsExpanded_FoldedAndOpen_GivesTheHeaderTheCornersOfItsPlace()
        {
            var (_, first, _) = ShowTwoCards();
            var header = Part(first, "mainBorder");

            first.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(header));
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), header.CornerRadius);

            first.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(header));
        }

        [AvaloniaFact]
        public void Margin_NotSetByTheApplication_IsZero()
        {
            var expander = new ExpanderIndented { Header = "x" };
            TestWindow.Show(expander, 300, 200);

            Assert.Equal(new Thickness(0), expander.Margin);
        }

        [AvaloniaFact]
        public void Show_AFirstLevelCard_HasTheLevelOneBackground()
        {
            var (_, first, _) = ShowTwoCards();
            var header = first.GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder");

            var color = ((Avalonia.Media.ISolidColorBrush)header.Background!).Color;
            var level1 = Tokens.Color("SurfacePanelBrush");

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

            Assert.Equal(Tokens.Get<Thickness>("IconCellMargin").Left, left);
            Assert.Equal(Tokens.Get<double>("IconSize"), chevron.Bounds.Width);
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
            Assert.Equal(Tokens.Color("TextQuietBrush"), ((ISolidColorBrush)HeaderToggle(first).Foreground!).Color);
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

        // The optional parts of the header: the badge after the title, the summary, the count.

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

        private static ExpanderIndented ShowClosedGroup(string? iconKey, IBrush? iconBrush, string? summary, int count)
        {
            var expander = ShowGroup(iconKey, iconBrush, summary, count);
            expander.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            return expander;
        }

        [AvaloniaFact]
        public void IconKey_SetAndClosed_ShowsTheBadgeRightOfTheTitle()
        {
            var expander = ShowClosedGroup("Folder", Orange, null, 3);
            var badge = Part<Panel>(expander, "badge");
            var title = HeaderBorder(expander).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Filters").FindAncestorOfType<ContentPresenter>()!;
            var iconSize = Tokens.Get<double>("IconSize");

            var titleRight = title.TranslatePoint(new Point(title.Bounds.Width, 0), HeaderBorder(expander))!.Value.X;
            var badgeLeft = badge.TranslatePoint(new Point(), HeaderBorder(expander))!.Value.X;

            Assert.True(badge.IsEffectivelyVisible);
            Assert.Equal(iconSize, Part<AppIcon>(expander, "icon").Bounds.Width);
            Assert.Equal(iconSize, Part<AppIcon>(expander, "icon").Bounds.Height);
            Assert.Equal(titleRight + Tokens.Get<double>("SpacingSM"), badgeLeft);
        }

        [AvaloniaFact]
        public void IconKey_SetAndOpen_HidesTheBadge()
        {
            var expander = ShowGroup("Folder", Orange, null, 3);

            Assert.False(Part<Panel>(expander, "badge").IsVisible);
        }

        [AvaloniaFact]
        public void IconKey_NotSet_HidesTheBadgeWhenClosed()
        {
            var expander = ShowClosedGroup(null, null, null, 3);

            Assert.False(Part<Panel>(expander, "badge").IsVisible);
        }

        // The title is where the text of a tree row without a kind icon starts: the header has the disclosure cell only.
        [AvaloniaFact]
        public void IconKey_Set_StartsTheTitleAtTheTextOfATreeRowWithoutIcon()
        {
            var expander = ShowClosedGroup("Folder", Orange, null, 3);
            var title = HeaderBorder(expander).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Filters");
            var titleLeft = title.TranslatePoint(new Point(title.Padding.Left, 0), HeaderBorder(expander))!.Value.X;

            var row = new RowContent { HasDisclosureCell = true, Text = "Filters" };
            TestWindow.Show(row, 400, 100);
            var rowText = row.GetVisualDescendants().OfType<TextBlockHighlighted>().Single();
            var rowTextLeft = rowText.TranslatePoint(new Point(rowText.Padding.Left, 0), row)!.Value.X;

            Assert.Equal(rowTextLeft, titleLeft);
        }

        [AvaloniaFact]
        public void IconBrush_Set_IsTheForegroundOfTheIcon()
        {
            var expander = ShowGroup("Folder", Orange, null, 0);

            Assert.Same(Orange, Part<AppIcon>(expander, "icon").Foreground);
        }

        [AvaloniaFact]
        public void IconBrush_NotSet_GivesTheIconTheForegroundOfTheHeader()
        {
            var expander = ShowGroup("Folder", null, null, 0);

            Assert.Same(HeaderToggle(expander).Foreground, Part<AppIcon>(expander, "icon").Foreground);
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
            Assert.Equal(Tokens.Color("TextQuietBrush"), ((ISolidColorBrush)summary.Foreground!).Color);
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
            var expander = ShowClosedGroup("Folder", Orange, null, 3);
            var icon = Part<AppIcon>(expander, "icon");
            var count = Part<TextOutlined>(expander, "count");
            var cell = Part<Panel>(expander, "badge");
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
        public void Count_Zero_HidesTheBadgeWhenClosed()
        {
            var expander = ShowClosedGroup("Folder", Orange, null, 0);

            Assert.False(Part<Panel>(expander, "badge").IsVisible);
        }

        [AvaloniaFact]
        public void Count_One_ShowsTheBadgeWhenClosed()
        {
            var expander = ShowClosedGroup("Folder", Orange, null, 1);

            Assert.True(Part<Panel>(expander, "badge").IsVisible);
        }

        // The toggles slot at the right end of the header.

        [AvaloniaFact]
        public void Toggles_NotSet_LeaveNoPartInTheHeader()
        {
            var expander = ShowGroup(null, null, null, 0);

            Assert.False(Part<ContentPresenter>(expander, "PART_Toggles").IsVisible);
        }

        [AvaloniaFact]
        public void Toggles_Set_EndSpacingIconsBeforeTheRightEndOfTheHeader()
        {
            var toggle = new ToggleButton { Width = Tokens.Get<double>("ControlHeightXS"), Height = Tokens.Get<double>("ControlHeightXS") };
            var expander = new ExpanderIndented { Header = "Filters", Toggles = toggle, Content = new Border { Height = 80 } };
            TestWindow.Show(new StackPanel { Children = { expander } }, 400, 400);
            var header = HeaderBorder(expander);

            var right = toggle.TranslatePoint(new Point(toggle.Bounds.Width, 0), header)!.Value.X;

            Assert.True(toggle.IsEffectivelyVisible);
            Assert.Equal(header.Bounds.Width - Tokens.Get<double>("SpacingIcons"), right);
            Assert.Same(expander, toggle.GetLogicalParent());
        }

        // Expanders on top of each other take the colors of their level: the outer one level 1, the next one level 2, and the innermost level 3.

        private static readonly string[] LevelBrushes = { "SurfacePanelBrush", "SurfaceCardBrush", "SurfaceRaisedBrush" };

        private static Color Level(int level) => Tokens.Color(LevelBrushes[level - 1]);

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

        [AvaloniaFact]
        public void IsExpanded_ItemClosedAndOpen_GivesTheHeaderNoFillAndTheCornersOfTheCard()
        {
            var expander = (Expander)ShowExpander("ExpanderItem");
            var header = expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

            expander.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, ((ISolidColorBrush)header.Background!).Color.A);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), header.CornerRadius);

            expander.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ControlPositionRules.CornersOf(ControlPosition.Top, false, ControlPosition.All, Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft, CornerSide.All), header.CornerRadius);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Kinds))]
        public void Show_AnExpanderOfEachTheme_HasOnePanelCollapse(string kind)
        {
            var view = ShowExpander(kind);

            Assert.Single(view.GetVisualDescendants().OfType<PanelCollapse>());
        }
    }
}
