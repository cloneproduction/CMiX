// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes
{
    // The tokens of the tree keep the values of the tree design.
    public class TreeTokensTests
    {
        private static Color BrushColor(string key) => Tokens.Get<ISolidColorBrush>(key).Color;

        private static Color WhiteOverTheTreeBackground(double strength) =>
            ColorMix.Over(Colors.White, Tokens.Get<Color>("SurfaceSide"), strength);

        [AvaloniaTheory]
        [InlineData("ChevronBoxSize", 8)]
        [InlineData("TreeDropOutlineThickness", 1.5)]
        [InlineData("TreeToggleGap", 4)]
        public void Size_EachKey_HasTheValueOfTheSpec(string key, double expected)
        {
            Assert.Equal(expected, Tokens.Get<double>(key));
        }

        [AvaloniaFact]
        public void Space_EachKey_HasTheValueOfTheSpec()
        {
            Assert.Equal(new Thickness(0, 0, Tokens.Get<double>("SpacingIcons"), 0), Tokens.Get<Thickness>("EntryContentMargin"));
            Assert.Equal(new Thickness(Tokens.Get<double>("SpacingContent"), 0), Tokens.Get<Thickness>("IconCellMargin"));
            Assert.Equal(new Thickness(4, 0, 6, 2), Tokens.Get<Thickness>("EntryNamePadding"));
            Assert.Equal(new Thickness(0, 0, 6, 0), Tokens.Get<Thickness>("EntryNameBoxPadding"));
            Assert.Equal(new Thickness(8, 8, 0, 8), Tokens.Get<Thickness>("TreeMargin"));
            Assert.Equal(new Thickness(4), Tokens.Get<Thickness>("TreeToolbarPadding"));
        }

        [AvaloniaFact]
        public void TreeIndent_Token_IsTheChevronPartAndItsGap()
        {
            Assert.Equal(Tokens.Get<double>("ChevronBoxSize") + Tokens.Get<double>("SpacingContent"), Tokens.Get<double>("TreeIndent"));
        }

        [AvaloniaFact]
        public void ToggleColumnWidth_Token_IsFourSlotsAndTheThreeGaps()
        {
            var slot = Tokens.Get<double>("TreeToggleSize");
            var gap = Tokens.Get<double>("TreeToggleGap");

            Assert.Equal(slot + gap + slot + gap + slot + gap + slot, Tokens.Get<double>("TreeToggleColumnWidth"));
        }

        [AvaloniaTheory]
        [InlineData("TreeEntryDraggedBrush", 0.16)]
        [InlineData("TreeCardDropTargetBrush", 0.05)]
        public void Surface_EachOpaqueKey_IsWhiteOverTheTreeBackground(string key, double strength)
        {
            Assert.Equal(WhiteOverTheTreeBackground(strength), BrushColor(key));
        }

        [AvaloniaTheory]
        [InlineData("EntryRestBandBrush", "#0DFFFFFF")]
        [InlineData("EntryHoverBrush", "#17FFFFFF")]
        [InlineData("EntrySelectedBrush", "#1FFFFFFF")]
        [InlineData("EntrySelectedHoverBrush", "#29FFFFFF")]
        [InlineData("TreeEntryDraggedBrush", "#FF424242")]
        [InlineData("TreeEntryDimmedBandBrush", "#05FFFFFF")]
        [InlineData("OutlineActiveBrush", "#73FFFFFF")]
        [InlineData("OutlineHoverBrush", "#26FFFFFF")]
        public void Brush_EachKey_HasTheColourOfTheSpec(string key, string expected)
        {
            Assert.Equal(Color.Parse(expected), BrushColor(key));
        }

        [AvaloniaTheory]
        [InlineData("IconMutedBrush", "IconMuted")]
        [InlineData("SurfaceSideBrush", "SurfaceSide")]
        [InlineData("SurfaceToolbarBrush", "SurfaceToolbar")]
        public void Brush_EachSharedKey_IsTheColourOfTheTree(string key, string colour)
        {
            Assert.Equal(Tokens.Get<Color>(colour), BrushColor(key));
        }
    }
}
