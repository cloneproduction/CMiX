using Avalonia;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    // The rule that places a card next to an anchor: the four sides, the flip, the margin and the tip.
    public class PopupPlacementTests
    {
        private static readonly Rect Screen = new(0, 0, 1000, 600);
        private static readonly Size Card = new(200, 60);

        private static PlacementRequest Request(Rect anchor, PopupSide side, Rect? bounds = null, Size? card = null) =>
            new(anchor, card ?? Card, bounds ?? Screen, side);

        [Fact]
        public void Place_BottomWithRoom_PutsTheCardBelowTheAnchorAtTheGap()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 100, 80, 24), PopupSide.Bottom));

            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.False(result.Flipped);
            Assert.Equal(new Point(340, 132), result.Position);
        }

        [Fact]
        public void Place_TopWithRoom_PutsTheCardAboveTheAnchorAtTheGap()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 300, 80, 24), PopupSide.Top));

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.Equal(new Point(340, 232), result.Position);
        }

        [Fact]
        public void Place_RightWithRoom_PutsTheCardAtTheRightOfTheAnchorAtTheGap()
        {
            var result = PopupPlacement.Place(Request(new Rect(100, 200, 40, 24), PopupSide.Right));

            Assert.Equal(PopupSide.Right, result.Side);
            Assert.Equal(new Point(148, 182), result.Position);
        }

        [Fact]
        public void Place_LeftWithRoom_PutsTheCardAtTheLeftOfTheAnchorAtTheGap()
        {
            var result = PopupPlacement.Place(Request(new Rect(600, 200, 40, 24), PopupSide.Left));

            Assert.Equal(PopupSide.Left, result.Side);
            Assert.Equal(new Point(392, 182), result.Position);
        }

        [Fact]
        public void Place_NoRoomBelow_FlipsAbove()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 560, 80, 24), PopupSide.Bottom));

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(492, result.Position.Y);
        }

        [Fact]
        public void Place_NoRoomAbove_FlipsBelow()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 10, 80, 24), PopupSide.Top));

            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(42, result.Position.Y);
        }

        [Fact]
        public void Place_NoRoomAtTheRight_FlipsToTheLeft()
        {
            var result = PopupPlacement.Place(Request(new Rect(940, 200, 40, 24), PopupSide.Right));

            Assert.Equal(PopupSide.Left, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(732, result.Position.X);
        }

        [Fact]
        public void Place_NoRoomAtTheLeft_FlipsToTheRight()
        {
            var result = PopupPlacement.Place(Request(new Rect(10, 200, 40, 24), PopupSide.Left));

            Assert.Equal(PopupSide.Right, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(58, result.Position.X);
        }

        [Fact]
        public void Place_RoomOnNeitherSide_TakesTheSideWithMoreRoomAndStaysInTheBounds()
        {
            var bounds = new Rect(0, 0, 300, 100);
            var result = PopupPlacement.Place(Request(new Rect(100, 60, 80, 24), PopupSide.Bottom, bounds));

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.True(result.Position.Y >= 8);
            Assert.True(result.Position.Y + Card.Height <= 100 - 8 || result.Position.Y == 8);
        }

        [Fact]
        public void Place_NearTheRightEdge_StopsAtTheMarginAndKeepsTheTipOnTheTarget()
        {
            var request = Request(new Rect(940, 100, 40, 24), PopupSide.Bottom) with { Along = 975, AlignOffset = 28 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(1000 - 8 - 200, result.Position.X);
            Assert.Equal(975 - result.Position.X, result.TipOffset);
        }

        [Fact]
        public void Place_NearTheLeftEdge_StopsAtTheMargin()
        {
            var request = Request(new Rect(2, 100, 40, 24), PopupSide.Bottom) with { Along = 5, AlignOffset = 28 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(8, result.Position.X);
            Assert.Equal(6, result.TipOffset);
        }

        [Fact]
        public void Place_InTheBottomRightCorner_FlipsAndStopsAtTheMargin()
        {
            var request = Request(new Rect(950, 570, 40, 24), PopupSide.Bottom) with { Along = 980, AlignOffset = 28 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.Equal(new Point(792, 502), result.Position);
        }

        [Fact]
        public void Place_WithAPointAlong_PointsTheTipAtThePointNotAtTheMiddleOfTheAnchor()
        {
            var request = Request(new Rect(400, 100, 300, 24), PopupSide.Bottom) with { Along = 450, AlignOffset = 28 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(422, result.Position.X);
            Assert.Equal(28, result.TipOffset);
        }

        [Fact]
        public void Place_WithAnAlignOffset_LinesUpThatPointOfTheCardWithTheTarget()
        {
            var request = Request(new Rect(100, 200, 40, 24), PopupSide.Right) with { AlignOffset = 18 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(212 - 18, result.Position.Y);
            Assert.Equal(18, result.TipOffset);
        }

        [Fact]
        public void Place_WithoutAnAlignOffset_CentersTheCardOnTheTarget()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 100, 80, 24), PopupSide.Bottom));

            Assert.Equal(440 - 100, result.Position.X);
            Assert.Equal(100, result.TipOffset);
        }

        [Fact]
        public void Place_ATargetNearACornerOfTheCard_KeepsTheTipInsideTheInset()
        {
            var request = Request(new Rect(400, 100, 80, 24), PopupSide.Bottom) with { Along = 400, AlignOffset = 0, TipInset = 10 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(10, result.TipOffset);
        }

        [Fact]
        public void Place_BoundsAwayFromTheOrigin_UseTheBoundsNotTheOrigin()
        {
            var second = new Rect(-1920, 0, 1920, 1080);
            var request = Request(new Rect(-30, 100, 20, 24), PopupSide.Bottom, second) with { Along = -20, AlignOffset = 28 };

            var result = PopupPlacement.Place(request);

            Assert.Equal(-8 - 200, result.Position.X);
            Assert.Equal(132, result.Position.Y);
        }

        [Fact]
        public void Place_ACardLargerThanTheBounds_StartsAtTheMargin()
        {
            var bounds = new Rect(0, 0, 150, 40);
            var result = PopupPlacement.Place(Request(new Rect(50, 10, 20, 10), PopupSide.Bottom, bounds));

            Assert.Equal(8, result.Position.X);
            Assert.Equal(8, result.Position.Y);
        }

        [Theory]
        [InlineData(PopupSide.Bottom, PopupSide.Top)]
        [InlineData(PopupSide.Top, PopupSide.Bottom)]
        [InlineData(PopupSide.Right, PopupSide.Left)]
        [InlineData(PopupSide.Left, PopupSide.Right)]
        public void TipEdge_ForEachSide_FacesTheAnchor(PopupSide side, PopupSide edge)
        {
            var result = PopupPlacement.Place(Request(new Rect(480, 280, 40, 24), side));

            Assert.Equal(side, result.Side);
            Assert.Equal(edge, result.TipEdge);
        }

        private static readonly Size Menu = new(200, 150);

        private static PlacementRequest At(Rect anchor, Rect? bounds = null, Size? card = null) =>
            new(anchor, card ?? Menu, bounds ?? Screen, PopupSide.Bottom);

        private static Rect PointAt(double x, double y) => new(x, y, 0, 0);

        [Fact]
        public void Place_UnderCursorInTheMiddle_PutsTheMiddleOfTheAnchorEntryOnThePoint()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(500, 300)) with { AnchorEntryOffset = 30 });

            Assert.Equal(new Point(400, 270), result.Position);
            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.False(result.Flipped);
            Assert.Equal(600 - 16, result.MaxHeight);
        }

        [Fact]
        public void Place_UnderCursorNearTheRightEdge_SlidesLeftToTheMargin()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(990, 300)));

            Assert.Equal(1000 - 8 - 200, result.Position.X);
        }

        [Fact]
        public void Place_UnderCursorNearTheLeftEdge_SlidesRightToTheMargin()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(20, 300)));

            Assert.Equal(8, result.Position.X);
        }

        [Fact]
        public void Place_UnderCursorAPointInTheLeftMargin_PutsTheLeftEdgeOfTheCardOnThePoint()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(5, 300)));

            Assert.Equal(5, result.Position.X);
        }

        [Fact]
        public void Place_UnderCursorAPointInTheRightMargin_PutsTheRightEdgeOfTheCardOnThePoint()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(996, 300)));

            Assert.Equal(996 - 200, result.Position.X);
        }

        [Theory]
        [InlineData(2, 300)]
        [InlineData(998, 300)]
        [InlineData(500, 3)]
        [InlineData(500, 597)]
        [InlineData(1, 599)]
        public void Place_UnderCursorAPointInTheMargin_KeepsThePointInsideTheCardAndTheCardInsideTheBounds(double x, double y)
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(x, y)) with { AnchorEntryOffset = 30 });

            var rect = new Rect(result.Position, Menu);
            Assert.True(rect.Contains(new Point(x, y)));
            Assert.True(Screen.Contains(rect));
        }

        [Fact]
        public void Place_UnderCursorNearTheBottomEdge_SlidesUpAndDoesNotFlip()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(500, 590)) with { AnchorEntryOffset = 30 });

            Assert.Equal(600 - 8 - 150, result.Position.Y);
            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.False(result.Flipped);
        }

        [Fact]
        public void Place_UnderCursorNearTheTopEdge_SlidesDownToTheMargin()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(500, 10)) with { AnchorEntryOffset = 30 });

            Assert.Equal(8, result.Position.Y);
        }

        [Fact]
        public void Place_UnderCursorACardLargerThanTheBounds_StartsAtTheMarginAndTakesTheBoundsHeight()
        {
            var bounds = new Rect(0, 0, 300, 200);
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(150, 100), bounds, new Size(400, 500)));

            Assert.Equal(new Point(8, 8), result.Position);
            Assert.Equal(200 - 16, result.MaxHeight);
        }

        [Theory]
        [InlineData(980)]
        [InlineData(20)]
        [InlineData(500)]
        public void Place_UnderCursorAWideCard_KeepsThePointInsideTheCard(double x)
        {
            var card = new Size(600, 200);
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(x, 300), card: card) with { AnchorEntryOffset = 10 });

            var rect = new Rect(result.Position, card);
            Assert.True(rect.Contains(new Point(x, 300)));
        }

        [Fact]
        public void Place_UnderButtonWithRoomBelow_LinesUpTheStartEdgesBelowTheButton()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(400, 100, 80, 24)));

            Assert.Equal(new Point(400, 132), result.Position);
            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.False(result.Flipped);
            Assert.Equal(600 - 8 - 132, result.MaxHeight);
        }

        [Fact]
        public void Place_UnderButtonEndAlignment_LinesUpTheEndEdges()
        {
            var request = At(new Rect(400, 100, 80, 24)) with { Alignment = PopupAlignment.End };

            var result = PopupPlacement.Place(PopupPlace.UnderButton, request);

            Assert.Equal(480 - 200, result.Position.X);
        }

        [Fact]
        public void Place_UnderButtonNearTheRightEdge_SlidesLeftToTheMargin()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(950, 100, 40, 24)));

            Assert.Equal(1000 - 8 - 200, result.Position.X);
            Assert.Equal(132, result.Position.Y);
        }

        [Fact]
        public void Place_UnderButtonEndAlignmentNearTheLeftEdge_SlidesRightToTheMargin()
        {
            var request = At(new Rect(10, 100, 40, 24)) with { Alignment = PopupAlignment.End };

            var result = PopupPlacement.Place(PopupPlace.UnderButton, request);

            Assert.Equal(8, result.Position.X);
        }

        [Fact]
        public void Place_UnderButtonNearTheBottomEdge_OpensAboveWithTheRoomAbove()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(400, 500, 80, 24)));

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(500 - 8 - 150, result.Position.Y);
            Assert.Equal(500 - 8 - 8, result.MaxHeight);
        }

        [Fact]
        public void Place_UnderButtonNearTheTopEdge_OpensBelow()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(400, 10, 80, 24)));

            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.Equal(42, result.Position.Y);
            Assert.Equal(600 - 8 - 42, result.MaxHeight);
        }

        [Fact]
        public void Place_UnderButtonACardLargerThanTheRoomOnBothSides_TakesTheLargerRoomAndItsHeight()
        {
            var bounds = new Rect(0, 0, 1000, 200);
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(400, 120, 80, 24), bounds));

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.Equal(120 - 8 - 8, result.MaxHeight);
            Assert.Equal(8, result.Position.Y);
        }

        [Fact]
        public void Place_UnderButtonALockedSideBelowWithNoRoom_DoesNotFlip()
        {
            var request = At(new Rect(400, 500, 80, 24)) with { LockedSide = PopupSide.Bottom };

            var result = PopupPlacement.Place(PopupPlace.UnderButton, request);

            Assert.Equal(PopupSide.Bottom, result.Side);
            Assert.Equal(532, result.Position.Y);
            Assert.Equal(600 - 8 - 532, result.MaxHeight);
        }

        [Fact]
        public void Place_UnderButtonALockedSideAboveWithRoomBelow_StaysAbove()
        {
            var request = At(new Rect(400, 300, 80, 24)) with { LockedSide = PopupSide.Top };

            var result = PopupPlacement.Place(PopupPlace.UnderButton, request);

            Assert.Equal(PopupSide.Top, result.Side);
            Assert.Equal(300 - 8 - 150, result.Position.Y);
        }

        [Fact]
        public void Place_BesideEntryWithRoomOnTheRight_PutsTheTopOfTheCardAtTheTopOfTheEntry()
        {
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(100, 200, 220, 24)));

            Assert.Equal(new Point(328, 200), result.Position);
            Assert.Equal(PopupSide.Right, result.Side);
            Assert.False(result.Flipped);
            Assert.Equal(600 - 16, result.MaxHeight);
        }

        [Fact]
        public void Place_BesideEntryWithAFirstEntryOffset_PointsTheTipAtTheMiddleOfTheEntry()
        {
            var request = At(new Rect(100, 200, 220, 24)) with { AnchorEntryOffset = 30 };

            var result = PopupPlacement.Place(PopupPlace.BesideEntry, request);

            Assert.Equal(PopupSide.Left, result.TipEdge);
            Assert.Equal(212 - result.Position.Y, result.TipOffset);
        }

        [Fact]
        public void Place_BesideEntryNearTheTopEdge_KeepsTheTipInsideTheInset()
        {
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(100, -40, 220, 24)));

            Assert.Equal(6, result.TipOffset);
        }

        [Fact]
        public void Place_UnderButton_PointsTheTipAtTheMiddleOfTheButton()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(400, 100, 80, 24)));

            Assert.Equal(PopupSide.Top, result.TipEdge);
            Assert.Equal(40, result.TipOffset);
        }

        [Fact]
        public void Place_UnderButtonNearTheRightEdge_PointsTheTipAtTheButtonInsideTheInset()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderButton, At(new Rect(980, 100, 20, 24)));

            Assert.Equal(200 - 6, result.TipOffset);
        }

        [Fact]
        public void Place_UnderCursor_GivesNoTip()
        {
            var result = PopupPlacement.Place(PopupPlace.UnderCursor, At(PointAt(500, 300)));

            Assert.Equal(0, result.TipOffset);
        }

        [Fact]
        public void Place_BesideEntryWithAFirstEntryOffset_LinesUpTheFirstEntryWithTheEntry()
        {
            var request = At(new Rect(100, 200, 220, 24)) with { AnchorEntryOffset = 12 };

            var result = PopupPlacement.Place(PopupPlace.BesideEntry, request);

            Assert.Equal(200 - 12, result.Position.Y);
        }

        [Fact]
        public void Place_BesideEntryNearTheRightEdge_OpensOnTheLeft()
        {
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(700, 200, 220, 24)));

            Assert.Equal(PopupSide.Left, result.Side);
            Assert.True(result.Flipped);
            Assert.Equal(new Point(700 - 8 - 200, 200), result.Position);
        }

        [Fact]
        public void Place_BesideEntryALockedSideOnTheLeftNearTheLeftEdge_DoesNotFlipAndStopsAtTheMargin()
        {
            var request = At(new Rect(0, 200, 220, 24)) with { LockedSide = PopupSide.Left };

            var result = PopupPlacement.Place(PopupPlace.BesideEntry, request);

            Assert.Equal(PopupSide.Left, result.Side);
            Assert.Equal(8, result.Position.X);
        }

        [Fact]
        public void Place_BesideEntryALockedSideOnTheRightNearTheRightEdge_DoesNotFlip()
        {
            var request = At(new Rect(700, 200, 220, 24)) with { LockedSide = PopupSide.Right };

            var result = PopupPlacement.Place(PopupPlace.BesideEntry, request);

            Assert.Equal(PopupSide.Right, result.Side);
            Assert.Equal(1000 - 8 - 200, result.Position.X);
        }

        [Fact]
        public void Place_BesideEntryNearTheBottomEdge_SlidesUp()
        {
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(100, 550, 220, 24)));

            Assert.Equal(600 - 8 - 150, result.Position.Y);
        }

        [Fact]
        public void Place_BesideEntryNearTheTopEdge_SlidesDownToTheMargin()
        {
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(100, 2, 220, 24)));

            Assert.Equal(8, result.Position.Y);
        }

        [Fact]
        public void Place_BesideEntryACardTallerThanTheBounds_StartsAtTheMarginAndTakesTheBoundsHeight()
        {
            var bounds = new Rect(0, 0, 1000, 100);
            var result = PopupPlacement.Place(PopupPlace.BesideEntry, At(new Rect(100, 50, 220, 24), bounds));

            Assert.Equal(8, result.Position.Y);
            Assert.Equal(100 - 16, result.MaxHeight);
        }

        [Fact]
        public void Place_OldRule_HasNoMostHeight()
        {
            var result = PopupPlacement.Place(Request(new Rect(400, 100, 80, 24), PopupSide.Bottom));

            Assert.Equal(double.PositiveInfinity, result.MaxHeight);
        }
    }
}
