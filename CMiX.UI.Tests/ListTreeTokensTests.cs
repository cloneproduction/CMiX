// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Mathematics;
using Xunit;

namespace CMiX.UI.Tests
{
    // The tokens of the new list tree have the values of the spec in docs/tree-port-plan.md.
    public class ListTreeTokensTests
    {
        private static Color BrushColor(string key) => Tokens.Get<ISolidColorBrush>(key).Color;

        private static Color WhiteOverTheTreeBackground(double strength) =>
            ColorMix.Over(Colors.White, Tokens.Get<Color>("TreeBackground"), strength);

        [AvaloniaTheory]
        [InlineData("ListTreeRowHeight", 24)]
        [InlineData("ListTreeIndent", 16)]
        [InlineData("RowLeftBorderWidth", 3)]
        [InlineData("ListTreeDropOutlineThickness", 1.5)]
        [InlineData("ListTreeToggleSize", 14)]
        [InlineData("ListTreeToggleGap", 4)]
        [InlineData("ListTreeToggleColumnWidth", 32)]
        public void Size_EachKey_HasTheValueOfTheSpec(string key, double expected)
        {
            Assert.Equal(expected, Tokens.Get<double>(key));
        }

        [AvaloniaFact]
        public void Space_EachKey_HasTheValueOfTheSpec()
        {
            Assert.Equal(new Thickness(0, 0, Tokens.Get<double>("SpacingIcons"), 0), Tokens.Get<Thickness>("RowContentMargin"));
            Assert.Equal(new Thickness(5, 0), Tokens.Get<Thickness>("RowIconMargin"));
            Assert.Equal(new Thickness(5, 0), Tokens.Get<Thickness>("IconCellMargin"));
            Assert.Equal(new Thickness(4, 0, 6, 0), Tokens.Get<Thickness>("RowNamePadding"));
            Assert.Equal(new Thickness(0, 0, 6, 0), Tokens.Get<Thickness>("RowNameBoxPadding"));
            Assert.Equal(new Thickness(8, 8, 0, 8), Tokens.Get<Thickness>("ListTreeMargin"));
            Assert.Equal(new Thickness(4), Tokens.Get<Thickness>("ListTreeToolbarPadding"));
        }

        [AvaloniaFact]
        public void ToggleColumnWidth_Token_IsTwoSlotsAndTheGap()
        {
            var slot = Tokens.Get<double>("ListTreeToggleSize");

            Assert.Equal(slot + Tokens.Get<double>("ListTreeToggleGap") + slot, Tokens.Get<double>("ListTreeToggleColumnWidth"));
        }

        [AvaloniaTheory]
        [InlineData("ListTreeRowDraggedBrush", 0.16)]
        [InlineData("ListTreeCardDropTargetBrush", 0.05)]
        public void Surface_EachOpaqueKey_IsWhiteOverTheTreeBackground(string key, double strength)
        {
            Assert.Equal(WhiteOverTheTreeBackground(strength), BrushColor(key));
        }

        [AvaloniaTheory]
        [InlineData("RowRestBandBrush", "#0DFFFFFF")]
        [InlineData("RowHoverBrush", "#17FFFFFF")]
        [InlineData("RowSelectedBrush", "#1FFFFFFF")]
        [InlineData("RowSelectedHoverBrush", "#29FFFFFF")]
        [InlineData("ListTreeRowDraggedBrush", "#FF353538")]
        [InlineData("ListTreeRowDimmedBandBrush", "#05FFFFFF")]
        [InlineData("ListTreeRowCursorFrameBrush", "#73FFFFFF")]
        public void Brush_EachKey_HasTheColourOfTheSpec(string key, string expected)
        {
            Assert.Equal(Color.Parse(expected), BrushColor(key));
        }

        [AvaloniaTheory]
        [InlineData("ListTreeIconDimmedBrush", "Grey800")]
        [InlineData("ListTreeBackgroundBrush", "TreeBackground")]
        [InlineData("ListTreeToolbarBackgroundBrush", "Grey300")]
        public void Brush_EachSharedKey_IsTheColourOfTheTree(string key, string colour)
        {
            Assert.Equal(Tokens.Get<Color>(colour), BrushColor(key));
        }
    }
}
