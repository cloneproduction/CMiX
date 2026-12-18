// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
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

        public static TheoryData<string> Kinds => new() { "default", "ExpanderItem", "indented", "Card" };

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
        public void Bleed_SectionInABodyWithNoPaddingInACard_TouchesTheEdgesOfTheCardBody()
        {
            var section = Section(new Border { Height = 20 });
            var inner = new PanelSectionBody { Content = new StackPanel { Children = { section } } };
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

            Assert.Equal(new[] { 0, 1, 2 }, new[] { outer, middle, inner }.Select(PanelSectionBody.GetDepth));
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

            Assert.All(new[] { first, second }, inner =>
            {
                Assert.Equal(body.Padding.Left, TopLeftIn(inner, body).X, 3);
                Assert.Equal(contentWidth, inner.Bounds.Width, 3);
            });
        }
    }
}
