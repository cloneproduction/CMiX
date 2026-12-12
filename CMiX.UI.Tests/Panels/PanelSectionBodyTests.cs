// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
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
            if (paddingKey != null)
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
    }
}
