// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // A card of ExpanderItem has the fill and the outline of a tree entry. The header shows the fill of the card.
    public class ExpanderItemLookTests
    {
        private static Expander Show(bool isExpanded)
        {
            var card = new Expander { Theme = Tokens.Theme("ExpanderItem"), Header = "Header", Content = new Border { Height = 40 }, IsExpanded = isExpanded };
            TestWindow.Show(new StackPanel { Children = { card } }, 300, 200);
            Dispatcher.UIThread.RunJobs();
            return card;
        }

        private static Color ColorOf(IBrush? brush) => brush is ISolidColorBrush solid ? solid.Color : Colors.Transparent;

        private static void AssertNoFill(IBrush? brush) => Assert.Equal(0, ColorOf(brush).A);

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Show_ACard_HasTheFillAndTheOutlineOfATreeEntry(bool isExpanded)
        {
            var card = Show(isExpanded);
            var outline = Parts.Find<Border>(card, "outline");

            Assert.Equal(Tokens.Color("EntryRestBandBrush"), ColorOf(Parts.Find<Border>(card, "border").Background));
            Assert.Equal(Tokens.Color("OutlineWidgetBrush"), ColorOf(outline.BorderBrush));
            Assert.Equal(Tokens.Get<Avalonia.Thickness>("OutlineThickness"), outline.BorderThickness);
            Assert.False(outline.IsHitTestVisible);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Show_ACardAtRest_GivesTheHeaderNoOwnFill(bool isExpanded)
        {
            var card = Show(isExpanded);

            AssertNoFill(Parts.Find<ToggleButton>(card, "PART_toggle").Background);
            AssertNoFill(Parts.Find<Border>(card, "mainBorder").Background);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void PointerOver_TheHeader_GivesItTheHoverOfATreeEntry(bool isExpanded)
        {
            var card = Show(isExpanded);
            var toggle = Parts.Find<ToggleButton>(card, "PART_toggle");

            PseudoClassInput.Set(toggle, ":pointerover");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Color("EntryHoverBrush"), ColorOf(Parts.Find<Border>(card, "mainBorder").Background));
        }
    }
}
