// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    public class PopupPlaceStrategyTests
    {
        [Theory]
        [InlineData(PopupPlace.UnderCursor, typeof(UnderCursorStrategy))]
        [InlineData(PopupPlace.UnderButton, typeof(UnderButtonStrategy))]
        [InlineData(PopupPlace.BesideEntry, typeof(BesideEntryStrategy))]
        [InlineData(PopupPlace.CenterOfWindow, typeof(CenterOfWindowStrategy))]
        public void Of_EachPlace_GivesTheStrategyOfThePlace(PopupPlace place, System.Type strategy)
        {
            Assert.IsType(strategy, PopupPlaceStrategy.Of(place));
        }

        [Fact]
        public void Of_TheSamePlaceTwice_GivesTheSameStrategy()
        {
            Assert.Same(PopupPlaceStrategy.Of(PopupPlace.UnderButton), PopupPlaceStrategy.Of(PopupPlace.UnderButton));
        }

        [Theory]
        [InlineData(PopupPlace.UnderCursor, true)]
        [InlineData(PopupPlace.UnderButton, false)]
        [InlineData(PopupPlace.BesideEntry, false)]
        [InlineData(PopupPlace.CenterOfWindow, false)]
        public void PositionToKeep_EachPlace_KeepsThePositionOnlyUnderCursor(PopupPlace place, bool keeps)
        {
            var position = new Point(12, 34);

            var kept = PopupPlaceStrategy.Of(place).PositionToKeep(position);

            Assert.Equal(keeps ? position : (Point?)null, kept);
        }

        [Theory]
        [InlineData(PopupPlace.UnderCursor, false)]
        [InlineData(PopupPlace.UnderButton, true)]
        [InlineData(PopupPlace.BesideEntry, false)]
        [InlineData(PopupPlace.CenterOfWindow, false)]
        public void JoinsItsButton_EachPlace_IsTrueOnlyUnderButton(PopupPlace place, bool joins)
        {
            Assert.Equal(joins, PopupPlaceStrategy.Of(place).JoinsItsButton);
        }

        [AvaloniaTheory]
        [InlineData(PopupPlace.UnderButton)]
        [InlineData(PopupPlace.CenterOfWindow)]
        public void EntryOffset_UnderButtonAndCenterOfWindow_IsZero(PopupPlace place)
        {
            var offset = PopupPlaceStrategy.Of(place).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(0, offset);
        }

        [AvaloniaFact]
        public void EntryOffset_UnderCursorWithNoEntry_IsHalfTheCard()
        {
            var offset = PopupPlaceStrategy.Of(PopupPlace.UnderCursor).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(40, offset);
        }

        [AvaloniaFact]
        public void EntryOffset_BesideEntryWithNoEntry_IsZero()
        {
            var offset = PopupPlaceStrategy.Of(PopupPlace.BesideEntry).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(0, offset);
        }
    }
}
