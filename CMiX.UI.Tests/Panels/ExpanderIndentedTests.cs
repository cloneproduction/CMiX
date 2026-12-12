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
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
    // The expander card: open by default, a rounded card with no margin of its own, the header entry, the colors of the levels,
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

        // The header of an Expander in the theme is a box with a content panel: the chevron at the padding, then the text part.
        [AvaloniaFact]
        public void Show_AnExpanderInTheTheme_StartsTheChevronAtThePaddingAndTheTextAfterIt()
        {
            var expander = new Expander { Header = "Peers", Content = new Border() };
            TestWindow.Show(expander, 200, 200);
            var header = expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();
            var text = header.GetVisualDescendants().OfType<TextBlock>().Single();
            var padding = Tokens.Get<Thickness>("PaddingContent").Left;

            Assert.Equal(padding, chevron.TranslatePoint(default, header)!.Value.X, 3);
            Assert.Equal(Tokens.Get<Thickness>("PaddingText"), text.Padding);
            Assert.Equal(padding + Tokens.Get<double>("IconSize") + Tokens.Get<double>("SpacingContent"), text.TranslatePoint(default, header)!.Value.X, 3);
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

        // A section that reaches the edges of a body has square corners. A section with no body above keeps the round corners.

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Show_ASectionInACardBody_HasSquareCorners(bool open)
        {
            var section = new ExpanderIndented { Header = "Folds", IsExpanded = open, Content = new Border { Height = 40 } };
            var card = new Card { Title = "Kaleidoscope", IsExpanded = true, Content = new StackPanel { Children = { section } } };
            TestWindow.Show(new StackPanel { Children = { card } }, 400, 400);

            Assert.Equal(default, Part(section, "mainBorder").CornerRadius);
            Assert.Equal(default, Part(section, "contentBackground").CornerRadius);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Show_ASectionInABodyWithNoPadding_HasSquareCorners(bool open)
        {
            var section = new ExpanderIndented { Header = "Folds", IsExpanded = open, Content = new Border { Height = 40 } };
            var body = new PanelSectionBody { StartsSurface = true, Content = new StackPanel { Children = { section } } };
            TestWindow.Show(new StackPanel { Children = { body } }, 400, 400);

            Assert.Equal(new Thickness(0), PanelSectionBody.GetInset(section));
            Assert.Equal(default, Part(section, "mainBorder").CornerRadius);
            Assert.Equal(default, Part(section, "contentBackground").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ASectionInASection_HasSquareCorners()
        {
            var inner = new ExpanderIndented { Header = "Inner", Content = new Border { Height = 40 } };
            var outer = new ExpanderIndented { Header = "Outer", Content = new StackPanel { Children = { inner } } };
            TestWindow.Show(new StackPanel { Children = { outer } }, 400, 400);

            Assert.Equal(default, Part(inner, "mainBorder").CornerRadius);
            Assert.Equal(default, Part(inner, "contentBackground").CornerRadius);
            Assert.NotEqual(default, Part(outer, "mainBorder").CornerRadius);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Show_ASectionAtTheRoot_KeepsCornerRadiusAll(bool open)
        {
            var section = new ExpanderIndented { Header = "Peers", IsExpanded = open, Content = new Border { Height = 40 } };
            TestWindow.Show(new StackPanel { Children = { section } }, 400, 400);
            var radius = Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;

            var header = new CornerRadius(radius);
            if (open)
                header = new CornerRadius(radius, radius, 0, 0);
            Assert.Equal(header, Part(section, "mainBorder").CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, radius, radius), Part(section, "contentBackground").CornerRadius);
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

        // The header is an entry of the tree: the chevron in the icon cell, the name in SemiBold, the rest band when closed.

        private static Border HeaderBorder(ExpanderIndented expander) =>
            expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

        [AvaloniaFact]
        public void Show_AHeader_IsAnEntryOfTheMediumHeight()
        {
            var (_, first, _) = ShowTwoCards();

            Assert.Equal(Tokens.EntryHeight, HeaderBorder(first).Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_AHeader_PutsTheChevronBoxAtThePaddingOfTheBox()
        {
            var (_, first, _) = ShowTwoCards();
            var header = HeaderBorder(first);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();

            var left = chevron.TranslatePoint(new Point(), header)!.Value.X;

            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left, left);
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

            Assert.Equal(Tokens.Color("EntryRestBandBrush"), Header(first));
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

        // The header draws the shared content of an entry, with the look of the header before EntryContent.

        private static TextBlock NameOf(ExpanderIndented expander, string name) =>
            HeaderBorder(expander).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == name);

        // The text part of the name: the Border that pads the text with PaddingText.
        private static Border NamePartOf(ExpanderIndented expander, string name) =>
            (Border)NameOf(expander, name).GetVisualParent()!;

        private static double MiddleOf(Control part, Visual header) =>
            part.TranslatePoint(new Point(0, part.Bounds.Height / 2), header)!.Value.Y;

        private static Color ForegroundOf(TextBlock text) => ((ISolidColorBrush)text.Foreground!).Color;

        [AvaloniaFact]
        public void Header_ASection_HoldsOneEntryContent()
        {
            var (_, first, _) = ShowTwoCards();

            var entry = Assert.Single(HeaderBorder(first).GetVisualDescendants().OfType<EntryContent>());
            Assert.Equal("Transform", entry.Text);
        }

        [AvaloniaFact]
        public void Header_ASectionAndATreeEntry_StartTheNameAtTheSameX()
        {
            var (_, first, _) = ShowTwoCards();
            var name = NameOf(first, "Transform");
            var sectionLeft = name.TranslatePoint(new Point(name.Padding.Left, 0), HeaderBorder(first))!.Value.X;

            var entry = new EntryContent { HasDisclosureCell = true, CanOpen = true, Text = "Transform" };
            TestWindow.Show(entry, 400, 100);
            var entryText = entry.GetVisualDescendants().OfType<TextBlockHighlighted>().Single();
            var entryLeft = entryText.TranslatePoint(new Point(entryText.Padding.Left, 0), entry)!.Value.X;

            Assert.Equal(entryLeft, sectionLeft);
            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("IconSize") + Tokens.Get<double>("SpacingContent") + Tokens.Get<Thickness>("PaddingText").Left, sectionLeft);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Header_OpenAndClosed_CentersTheNameAndTheChevronInTheHeight(bool open)
        {
            var (_, first, _) = ShowTwoCards();
            first.IsExpanded = open;
            Dispatcher.UIThread.RunJobs();
            var header = HeaderBorder(first);
            var chevron = header.GetVisualDescendants().OfType<Chevron>().Single();
            var middle = Tokens.Get<double>("ControlHeightMD") / 2;

            Assert.Equal(middle, MiddleOf(NamePartOf(first, "Transform"), header), 3);
            Assert.Equal(middle, MiddleOf(chevron, header), 3);
            Assert.Equal(Tokens.Get<double>("IconSize"), chevron.Bounds.Width);
        }

        [AvaloniaTheory]
        [InlineData(true, false, "ForegroundBrush")]
        [InlineData(false, false, "TextQuietBrush")]
        [InlineData(true, true, "ForegroundBrush")]
        [InlineData(false, true, "ForegroundBrush")]
        public void Header_EachState_GivesTheNameTheForegroundOfTheState(bool open, bool pointerOver, string brush)
        {
            var (_, first, _) = ShowTwoCards();
            first.IsExpanded = open;
            PseudoClassInput.Set(HeaderToggle(first), ":pointerover", pointerOver);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color(brush), ForegroundOf(NameOf(first, "Transform")));
        }

        // The optional parts of the header.

        private static ExpanderIndented ShowSection()
        {
            var expander = new ExpanderIndented { Header = "Filters", Content = new Border { Height = 80 } };
            TestWindow.Show(new StackPanel { Children = { expander } }, 400, 400);
            return expander;
        }

        private static T Part<T>(ExpanderIndented expander, string name) where T : Control =>
            expander.GetVisualDescendants().OfType<T>().First(part => part.Name == name);

        // The suffix slot after the name.

        [AvaloniaFact]
        public void Suffix_Set_FollowsTheNameAndIsALogicalChildOfTheSection()
        {
            var suffix = new Border { Width = Tokens.Get<double>("IconSize"), Height = Tokens.Get<double>("IconSize") };
            var expander = new ExpanderIndented { Header = "Filters", Suffix = suffix, Content = new Border { Height = 80 } };
            TestWindow.Show(new StackPanel { Children = { expander } }, 400, 400);
            var name = NamePartOf(expander, "Filters");

            var nameRight = name.TranslatePoint(new Point(name.Bounds.Width, 0), HeaderBorder(expander))!.Value.X;
            var suffixLeft = suffix.TranslatePoint(new Point(), HeaderBorder(expander))!.Value.X;

            Assert.True(suffix.IsEffectivelyVisible);
            Assert.Equal(nameRight + Tokens.SpacingSM, suffixLeft);
            Assert.Same(expander, suffix.GetLogicalParent());
        }

        // The toggles slot at the right end of the header.

        [AvaloniaFact]
        public void Toggles_NotSet_LeaveTheSlotOfTheSectionEmpty()
        {
            var expander = ShowSection();
            var slot = expander.GetVisualDescendants().OfType<ContentPresenter>().Last(part => part.Name == "PART_Toggles");

            Assert.Equal(0, slot.Bounds.Width);
        }

        [AvaloniaFact]
        public void Toggles_Set_EndSpacingContentAndSpacingIconsBeforeTheRightEndOfTheHeader()
        {
            var toggle = new ToggleButton { Width = Tokens.Get<double>("ControlHeightXS"), Height = Tokens.Get<double>("ControlHeightXS") };
            var expander = new ExpanderIndented { Header = "Filters", Toggles = toggle, Content = new Border { Height = 80 } };
            TestWindow.Show(new StackPanel { Children = { expander } }, 400, 400);
            var header = HeaderBorder(expander);

            var right = toggle.TranslatePoint(new Point(toggle.Bounds.Width, 0), header)!.Value.X;

            Assert.True(toggle.IsEffectivelyVisible);
            Assert.Equal(header.Bounds.Width - Tokens.Get<double>("SpacingContent") - Tokens.Get<double>("SpacingIcons"), right);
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
