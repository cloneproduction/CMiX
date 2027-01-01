// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Panels;

// Each expander theme and the card hold one PanelSectionBody: the padding, the edit loop and no clip inside.
public class PanelSectionBodyTests
{
    private static Control ShowSection(string kind, Control content)
    {
        Control view = kind switch
        {
            "indented" => new ExpanderIndented { Header = "Header", Content = content },
            "ExpanderItem" => new Expander { Theme = Tokens.Theme("ExpanderItem"), Header = "Header", Content = content },
            "Card" => new Card { Title = "Header", IsExpanded = true, Content = content },
            _ => new Expander { Header = "Header", Content = content }
        };
        TestWindow.Show(new StackPanel { Children = { view } }, 300, 400);
        return view;
    }

    private static PanelSectionBody BodyOf(Control view) =>
        Assert.Single(view.GetVisualDescendants().OfType<PanelSectionBody>());

    public static TheoryData<string, string?> KindsAndPaddings => new()
    {
        { "default", null },
        { "ExpanderItem", null },
        { "indented", "PaddingSection" },
        { "Card", "PaddingSection" }
    };

    [AvaloniaTheory]
    [MemberData(nameof(KindsAndPaddings))]
    public void Show_EachTheme_HasOneBodyWithItsPadding(string kind, string? paddingKey)
    {
        var body = BodyOf(ShowSection(kind, new Border { Height = 40 }));

        var expected = new Thickness();
        if (paddingKey is not null)
            expected = Tokens.Get<Thickness>(paddingKey);
        Assert.Equal(expected, body.Padding);
    }

    public static TheoryData<string> Kinds => ["default", "ExpanderItem", "indented", "Card"];

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Show_EachTheme_TheBodyIsAnEditLoop(string kind)
    {
        var body = BodyOf(ShowSection(kind, new Border { Height = 40 }));

        Assert.True(EditCycle.GetIsLoop(body));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Show_AContentControlInTheBody_DoesNotClip(string kind)
    {
        var inner = new ContentControl { Content = new Border { Height = 40 } };
        ShowSection(kind, new StackPanel { Children = { inner } });

        Assert.False(inner.ClipToBounds);
    }

    [AvaloniaFact]
    public void Show_ACard_TheExpanderAndItsHeaderDoNotClip()
    {
        var card = ShowSection("Card", new Border { Height = 40 });
        var expander = card.GetVisualDescendants().OfType<Expander>().Single();
        var toggle = expander.GetVisualDescendants().OfType<ToggleButton>().First(button => button.Name == "PART_toggle");

        var headerControls = toggle.GetVisualDescendants().OfType<ContentControl>().ToList();

        Assert.False(expander.ClipToBounds);
        Assert.False(toggle.ClipToBounds);
        Assert.NotEmpty(headerControls);
        Assert.All(headerControls, control => Assert.False(control.ClipToBounds, control.GetType().Name));
    }

    private static ExpanderIndented Section(Control content) =>
        new() { Header = "Section", Content = new StackPanel { Children = { content } } };

    private static ToggleButton HeaderOf(ExpanderIndented section) =>
        section.GetVisualDescendants().OfType<ToggleButton>().First(button => button.Name == "PART_toggle");

    private static PanelSectionBody CardBodyOf(Card card) =>
        card.GetVisualDescendants().OfType<PanelSectionBody>().First();

    private static Point TopLeftIn(Visual visual, Visual relativeTo) =>
        visual.TranslatePoint(new Point(), relativeTo)!.Value;

    [AvaloniaFact]
    public void Bleed_SectionInACard_HeaderTouchesTheEdgesOfTheBody()
    {
        var section = Section(new Border { Height = 20 });
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { section } } };
        TestWindow.Show(new StackPanel { Children = { card } }, 300, 400);

        var body = CardBodyOf(card);
        var header = HeaderOf(section);

        Assert.NotEqual(0, body.Padding.Left);
        Assert.Equal(0, TopLeftIn(header, body).X, 3);
        Assert.Equal(body.Bounds.Width, header.Bounds.Width, 3);
    }

    [AvaloniaFact]
    public void Show_ABodyThatSetsNoPadding_HasPaddingSection()
    {
        var body = new PanelSectionBody { Content = new Border { Height = 20 } };
        TestWindow.Show(body, 200, 100);

        Assert.Equal(Tokens.Get<Thickness>("PaddingSection"), body.Padding);
    }

    [AvaloniaFact]
    public void Bleed_SectionInABodyWithNoPaddingInACard_TouchesTheEdgesOfTheCardBody()
    {
        var section = Section(new Border { Height = 20 });
        var inner = new PanelSectionBody { Padding = default, Content = new StackPanel { Children = { section } } };
        var card = new Card { Title = "Card", IsExpanded = true, Content = inner };
        TestWindow.Show(new StackPanel { Children = { card } }, 300, 400);

        var body = CardBodyOf(card);
        var header = HeaderOf(section);

        Assert.Equal(0, TopLeftIn(header, body).X, 3);
        Assert.Equal(body.Bounds.Width, header.Bounds.Width, 3);
        Assert.Contains(":bleeds", section.Classes);
    }

    [AvaloniaFact]
    public void Bleed_ThreeDepths_ValuesStartAtTheSameX()
    {
        var first = new Border { Height = 20 };
        var second = new Border { Height = 20 };
        var third = new Border { Height = 20 };
        var inner = Section(third);
        var middle = Section(new StackPanel { Children = { second, inner } });
        var outer = Section(new StackPanel { Children = { first, middle } });
        var window = TestWindow.Show(new StackPanel { Children = { outer } }, 300, 400);

        Assert.Equal(TopLeftIn(first, window).X, TopLeftIn(second, window).X, 3);
        Assert.Equal(TopLeftIn(first, window).X, TopLeftIn(third, window).X, 3);
        Assert.Equal(first.Bounds.Width, second.Bounds.Width, 3);
        Assert.Equal(first.Bounds.Width, third.Bounds.Width, 3);
    }

    // The space below the last part of a body. The sections at the bottom end together, and only the innermost open one gives the space.

    private static ExpanderIndented SectionWith(params Control[] parts)
    {
        var stack = new StackPanelSections();
        stack.Children.AddRange(parts);
        return new ExpanderIndented { Header = "Section", Content = stack };
    }

    private static double BottomOf(Visual visual, Window window) =>
        visual.TranslatePoint(new Point(0, visual.Bounds.Height), window)!.Value.Y;

    private static void Open(ExpanderIndented section, bool isOpen)
    {
        foreach (var collapse in section.GetVisualDescendants().OfType<PanelCollapse>())
            collapse.Transitions = null;
        section.IsExpanded = isOpen;
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SpaceBelow_SectionsThatEndTogether_IsOnePadding(int count)
    {
        var row = new Border { Height = 20 };
        var outer = SectionWith(row);
        for (var i = 1; i < count; i++)
            outer = SectionWith(new Border { Height = 20 }, outer);
        var window = TestWindow.Show(new StackPanel { Children = { outer } }, 300, 600);

        Assert.Equal(20, row.Bounds.Height);
        Assert.Equal(Tokens.Get<double>("SpacingMD"), BottomOf(outer, window) - BottomOf(row, window), 3);
    }

    [AvaloniaFact]
    public void SpaceBelow_TheLastSectionClosesAndOpensTwoTimes_IsOnePadding()
    {
        var row = new Border { Height = 20 };
        var inner = SectionWith(row);
        var outer = SectionWith(new Border { Height = 20 }, new UserControl { Content = inner });
        var window = TestWindow.Show(new StackPanel { Children = { outer } }, 300, 600);
        var space = Tokens.Get<double>("SpacingMD");

        for (var time = 0; time < 2; time++)
        {
            Open(inner, false);
            Assert.Equal(space, BottomOf(outer, window) - BottomOf(HeaderOf(inner), window), 3);
            Open(inner, true);
            Assert.Equal(space, BottomOf(outer, window) - BottomOf(row, window), 3);
        }
    }

    [AvaloniaFact]
    public void SpaceBelow_ARowAppearsAfterTheLastSection_StaysBelowTheRow()
    {
        var inner = SectionWith(new Border { Height = 20 });
        var row = new Border { Height = 20, IsVisible = false };
        var outer = SectionWith(inner, row);
        var window = TestWindow.Show(new StackPanel { Children = { outer } }, 300, 600);

        row.IsVisible = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Tokens.Get<double>("SpacingMD"), BottomOf(outer, window) - BottomOf(row, window), 3);
        Assert.Equal(default, ContentOf(inner).CornerRadius);
    }

    private static BorderPositioned ContentOf(ExpanderIndented section) =>
        section.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "contentBackground");

    [AvaloniaFact]
    public void Corners_SectionsThatEndTogether_AreTheBottomCornersOfTheOuterOne()
    {
        var inner = SectionWith(new Border { Height = 20 });
        var middle = SectionWith(new Border { Height = 20 }, inner);
        var outer = SectionWith(middle);
        TestWindow.Show(new StackPanel { Children = { outer } }, 300, 600);

        Assert.NotEqual(default, ContentOf(outer).CornerRadius);
        Assert.Equal(ContentOf(outer).CornerRadius, ContentOf(middle).CornerRadius);
        Assert.Equal(ContentOf(outer).CornerRadius, ContentOf(inner).CornerRadius);
    }

    [AvaloniaFact]
    public void Corners_ASectionAtTheBottomOfACard_AreTheBottomCornersOfTheCard()
    {
        var first = SectionWith(new Border { Height = 20 });
        var last = SectionWith(new Border { Height = 20 });
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanelSections { Children = { first, last } } };
        TestWindow.Show(new StackPanel { Children = { card } }, 300, 600);
        var radius = Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;

        Assert.Equal(default, ContentOf(first).CornerRadius);
        Assert.Equal(new CornerRadius(0, 0, radius, radius), ContentOf(last).CornerRadius);
    }

    private static Control ViewWith(string kind, StackPanelSections parts)
    {
        if (kind == "Card")
            return new Card { Title = "Card", IsExpanded = true, Content = parts };

        return new ExpanderIndented { Header = "Section", Content = parts };
    }

    private static CornerRadius BottomCorners()
    {
        var radius = Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;
        return new CornerRadius(0, 0, radius, radius);
    }

    [AvaloniaTheory]
    [InlineData("Card")]
    [InlineData("indented")]
    public void Corners_TheBodyLeavesTheWindowAndComesBack_AreRightBeforeTheLayout(string kind)
    {
        var first = SectionWith(new Border { Height = 20 });
        var last = SectionWith(new Border { Height = 20 });
        var view = ViewWith(kind, new StackPanelSections { Children = { first, last } });
        var host = new StackPanel { Children = { view } };
        TestWindow.Show(host, 300, 600);

        for (var time = 0; time < 2; time++)
        {
            host.Children.Remove(view);
            Dispatcher.UIThread.RunJobs();
            host.Children.Add(view);

            Assert.Equal(default, ContentOf(first).CornerRadius);
            Assert.Equal(BottomCorners(), ContentOf(last).CornerRadius);

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(default, ContentOf(first).CornerRadius);
            Assert.Equal(BottomCorners(), ContentOf(last).CornerRadius);
        }
    }

    [AvaloniaTheory]
    [InlineData("Card")]
    [InlineData("indented")]
    public void Corners_TheLastPartChangesWhileTheBodyIsOut_AreSquareOnTheSectionBefore(string kind)
    {
        var last = SectionWith(new Border { Height = 20 });
        var parts = new StackPanelSections { Children = { last } };
        var view = ViewWith(kind, parts);
        var host = new StackPanel { Children = { view } };
        TestWindow.Show(host, 300, 600);

        for (var time = 0; time < 2; time++)
        {
            Assert.Equal(BottomCorners(), ContentOf(last).CornerRadius);
            var before = last;
            last = SectionWith(new Border { Height = 20 });

            host.Children.Remove(view);
            Dispatcher.UIThread.RunJobs();
            parts.Children.Add(last);
            host.Children.Add(view);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(default, ContentOf(before).CornerRadius);
            Assert.Equal(BottomCorners(), ContentOf(last).CornerRadius);
        }
    }

    private static ToggleButton? HeaderAt(Window window, Point point) =>
        (window.InputHitTest(point) as Visual)?.FindAncestorOfType<ToggleButton>(includeSelf: true);

    [AvaloniaFact]
    public void Bleed_ThroughAUserControl_IsNotClipped()
    {
        var section = Section(new Border { Height = 20 });
        var userControl = new UserControl { Content = new StackPanel { Children = { section } } };
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { userControl } } };
        var window = TestWindow.ShowWithoutClips(new StackPanel { Children = { card } }, 300, 400);
        TestWindow.Render();

        var body = CardBodyOf(card);
        var header = HeaderOf(section);
        var left = TopLeftIn(header, window);
        var middleY = left.Y + header.Bounds.Height / 2;

        Assert.Equal(body.Bounds.Width, header.Bounds.Width, 3);
        Assert.True(left.X < TopLeftIn(userControl, window).X);
        Assert.Same(header, HeaderAt(window, new Point(left.X + 1, middleY)));
        Assert.Same(header, HeaderAt(window, new Point(left.X + header.Bounds.Width - 1, middleY)));
    }

    [AvaloniaFact]
    public void Bleed_ThroughAnItemsControl_IsNotClipped()
    {
        var section = Section(new Border { Height = 20 });
        var list = new ItemsControl { ItemsSource = new[] { section } };
        var card = new Card { Title = "Card", IsExpanded = true, Content = list };
        var window = TestWindow.ShowWithoutClips(new StackPanel { Children = { card } }, 300, 400);
        TestWindow.Render();

        var header = HeaderOf(section);
        var left = TopLeftIn(header, window);
        var middleY = left.Y + header.Bounds.Height / 2;

        Assert.Equal(CardBodyOf(card).Bounds.Width, header.Bounds.Width, 3);
        Assert.Same(header, HeaderAt(window, new Point(left.X + 1, middleY)));
        Assert.Same(header, HeaderAt(window, new Point(left.X + header.Bounds.Width - 1, middleY)));
    }

    [AvaloniaFact]
    public void Bleed_PressOnTheOuterBand_OpensTheSection()
    {
        var section = Section(new Border { Height = 20 });
        section.IsExpanded = false;
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { section } } };
        var window = TestWindow.ShowWithoutClips(new StackPanel { Children = { card } }, 300, 400);
        TestWindow.Render();

        var sectionLeft = TopLeftIn(section, window);
        var header = HeaderOf(section);
        var outerBand = new Point(sectionLeft.X - CardBodyOf(card).Padding.Left / 2, TopLeftIn(header, window).Y + header.Bounds.Height / 2);

        PointerInput.Click(window, outerBand);

        Assert.True(section.IsExpanded);
    }

    [AvaloniaFact]
    public void Bleed_SectionAtTheRootOfAPanel_DoesNotBleed()
    {
        var section = Section(new Border { Height = 20 });
        var panel = new Border
        {
            Padding = Tokens.Get<Thickness>("PaddingPanel"),
            Child = new StackPanel { Children = { section } }
        };
        TestWindow.Show(panel, 300, 400);

        var header = HeaderOf(section);

        Assert.Equal(default, PanelSectionBody.GetInset(section));
        Assert.Equal(0, TopLeftIn(header, section).X, 3);
        Assert.Equal(section.Bounds.Width, header.Bounds.Width, 3);
    }

    [AvaloniaFact]
    public void Depth_SectionAtTheRoot_IsZero()
    {
        var section = Section(new Border { Height = 20 });
        TestWindow.Show(new StackPanel { Children = { section } }, 300, 400);

        Assert.Equal(0, PanelSectionBody.GetDepth(section));
    }

    [AvaloniaFact]
    public void Depth_SectionInACard_IsOne()
    {
        var section = Section(new Border { Height = 20 });
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { section } } };
        TestWindow.Show(new StackPanel { Children = { card } }, 300, 400);

        Assert.Equal(1, PanelSectionBody.GetDepth(section));
    }

    [AvaloniaFact]
    public void Depth_SectionInACardInASection_IsOne()
    {
        var inner = Section(new Border { Height = 20 });
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { inner } } };
        var outer = Section(card);
        TestWindow.Show(new StackPanel { Children = { outer } }, 300, 400);

        Assert.Equal(0, PanelSectionBody.GetDepth(outer));
        Assert.Equal(1, PanelSectionBody.GetDepth(inner));
    }

    [AvaloniaFact]
    public void Depth_ThreeNestedSections_AreZeroOneTwo()
    {
        var inner = Section(new Border { Height = 20 });
        var middle = Section(inner);
        var outer = Section(middle);
        TestWindow.Show(new StackPanel { Children = { outer } }, 300, 400);

        Assert.Equal([0, 1, 2], new[] { outer, middle, inner }.Select(PanelSectionBody.GetDepth));
    }

    [AvaloniaFact]
    public void Bleed_ListOfCardsInABody_StaysInset()
    {
        var first = new Card { Title = "First", IsExpanded = false };
        var second = new Card { Title = "Second", IsExpanded = false };
        var card = new Card { Title = "Card", IsExpanded = true, Content = new StackPanel { Children = { first, second } } };
        TestWindow.Show(new StackPanel { Children = { card } }, 300, 400);

        var body = CardBodyOf(card);
        var contentWidth = body.Bounds.Width - body.Padding.Left - body.Padding.Right;

        Assert.All([first, second], inner =>
        {
            Assert.Equal(body.Padding.Left, TopLeftIn(inner, body).X, 3);
            Assert.Equal(contentWidth, inner.Bounds.Width, 3);
        });
    }
}
