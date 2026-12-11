using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes
{
    // XAML cannot add two tokens. These tests keep the tokens of Geometry.axaml that are sums of other tokens in step.
    public class GeometryTokenTests
    {
        private static double Size(string key) => Tokens.Get<double>(key);

        private static Thickness Space(string key) => Tokens.Get<Thickness>(key);

        [AvaloniaFact]
        public void ScrollBarSize_Token_IsTheThicknessPlusTwoMargins()
        {
            var margin = Space("ScrollBarMargin");

            Assert.Equal(Size("ScrollBarSize"), Size("ScrollBarThickness") + margin.Left + margin.Right);
        }

        [AvaloniaFact]
        public void ScrollBarGutter_Token_IsTheScrollBarSizeAtTheRight()
        {
            Assert.Equal(new Thickness(0, 0, Size("ScrollBarSize"), 0), Space("ScrollBarGutter"));
        }

        [AvaloniaFact]
        public void SplitterRowOverlap_Token_IsMinusHalfTheSplitterSize()
        {
            Assert.Equal(new Thickness(0, -Size("SplitterSize") / 2), Space("SplitterRowOverlap"));
        }

        [AvaloniaFact]
        public void AreaEdgeOverlaps_EachToken_LeavesAGapOfSpacingMD()
        {
            var half = (Size("SplitterSize") - Size("SpacingMD")) / 2;

            Assert.Equal(new Thickness(-half, 0), Space("AreaEdgeColumnOverlap"));
            Assert.Equal(new Thickness(0, -half), Space("AreaEdgeRowOverlap"));
        }

        [AvaloniaFact]
        public void PaddingPanels_Token_IsSpacingMD()
        {
            Assert.Equal(new Thickness(Size("SpacingMD")), Space("PaddingPanels"));
        }

        [AvaloniaFact]
        public void PaddingPanelSideContent_Token_IsTheInnerRadiusAtTheBottom()
        {
            var radius = Tokens.Get<CornerRadius>("CornerRadiusAll").BottomLeft;

            Assert.Equal(new Thickness(0, 0, 0, radius - Space("OutlineThickness").Bottom), Space("PaddingPanelSideContent"));
        }

        [AvaloniaFact]
        public void TreeToggles_EachToken_IsTheIconButtonOfEveryEntry()
        {
            Assert.Equal(Size("ControlHeightXS"), Size("TreeToggleSize"));
            Assert.Equal(Size("SpacingIcons"), Size("TreeToggleGap"));
            Assert.Equal(4 * Size("ControlHeightXS") + 3 * Size("SpacingIcons"), Size("TreeToggleColumnWidth"));
            Assert.Equal(Size("TreeToggleGap") + Size("TreeToggleColumnWidth"), Size("TreeToggleWidth"));
        }

        [AvaloniaFact]
        public void Paddings_EachToken_IsAStepOfTheSpacingScale()
        {
            Assert.Equal(new Thickness(Size("SpacingMD")), Space("PaddingPanel"));
            Assert.Equal(new Thickness(Size("SpacingMD")), Space("PaddingSection"));
            Assert.Equal(new Thickness(Size("SpacingMD"), 0), Space("PaddingControl"));
            Assert.Equal(new Thickness(Size("SpacingSM"), 0), Space("PaddingControlTight"));
            Assert.Equal(new Thickness(Size("SpacingSM")), Space("PaddingTight"));
            Assert.Equal(new Thickness(0, Size("SpacingSM")), Space("PaddingRule"));        }

        [AvaloniaFact]
        public void PaddingGapHalf_Token_IsHalfOfSpacingItemAboveAndBelow()
        {
            Assert.Equal(new Thickness(0, Size("SpacingItem") / 2), Space("PaddingGapHalf"));
        }

        [AvaloniaFact]
        public void TreeEntryGap_Token_IsSpacingItem()
        {
            Assert.Equal(Size("SpacingItem"), Size("TreeEntryGap"));
        }

        [AvaloniaFact]
        public void Gaps_EachToken_IsAStepOfTheSpacingScaleOrAControlHeight()
        {
            Assert.Equal(new Thickness(Size("SpacingSM"), 0, 0, 0), Space("GapStartSM"));
            Assert.Equal(new Thickness(Size("SpacingMD"), 0, 0, 0), Space("GapStartMD"));
            Assert.Equal(new Thickness(Size("SpacingLG"), 0, 0, 0), Space("GapStartLG"));
            Assert.Equal(new Thickness(Size("ControlHeightMD"), 0, 0, 0), Space("GapStartControl"));
            Assert.Equal(new Thickness(0, 0, Size("SpacingMD"), 0), Space("GapEndMD"));
            Assert.Equal(new Thickness(0, 0, Size("ControlHeightMD"), 0), Space("GapEndControl"));
        }
    }
}
