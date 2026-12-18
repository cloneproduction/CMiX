// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    public class PopupPlaceRulesTests
    {
        [Theory]
        [InlineData(PopupPlace.UnderCursor, typeof(UnderCursorRules))]
        [InlineData(PopupPlace.UnderButton, typeof(UnderButtonRules))]
        [InlineData(PopupPlace.BesideEntry, typeof(BesideEntryRules))]
        [InlineData(PopupPlace.CenterOfWindow, typeof(CenterOfWindowRules))]
        public void Of_EachPlace_GivesTheRulesOfThePlace(PopupPlace place, System.Type rules)
        {
            Assert.IsType(rules, PopupPlaceRules.Of(place));
        }

        [Fact]
        public void Of_TheSamePlaceTwice_GivesTheSameRules()
        {
            Assert.Same(PopupPlaceRules.Of(PopupPlace.UnderButton), PopupPlaceRules.Of(PopupPlace.UnderButton));
        }

        [Theory]
        [InlineData(PopupPlace.UnderCursor, true)]
        [InlineData(PopupPlace.UnderButton, false)]
        [InlineData(PopupPlace.BesideEntry, false)]
        [InlineData(PopupPlace.CenterOfWindow, false)]
        public void PositionToKeep_EachPlace_KeepsThePositionOnlyUnderCursor(PopupPlace place, bool keeps)
        {
            var position = new Point(12, 34);

            var kept = PopupPlaceRules.Of(place).PositionToKeep(position);

            Assert.Equal(keeps ? position : (Point?)null, kept);
        }

        [Theory]
        [InlineData(PopupPlace.UnderCursor, false)]
        [InlineData(PopupPlace.UnderButton, true)]
        [InlineData(PopupPlace.BesideEntry, false)]
        [InlineData(PopupPlace.CenterOfWindow, false)]
        public void JoinsItsButton_EachPlace_IsTrueOnlyUnderButton(PopupPlace place, bool joins)
        {
            Assert.Equal(joins, PopupPlaceRules.Of(place).JoinsItsButton);
        }

        [AvaloniaTheory]
        [InlineData(PopupPlace.UnderButton)]
        [InlineData(PopupPlace.CenterOfWindow)]
        public void EntryOffset_UnderButtonAndCenterOfWindow_IsZero(PopupPlace place)
        {
            var offset = PopupPlaceRules.Of(place).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(0, offset);
        }

        [AvaloniaFact]
        public void EntryOffset_UnderCursorWithNoEntry_IsHalfTheCard()
        {
            var offset = PopupPlaceRules.Of(PopupPlace.UnderCursor).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(40, offset);
        }

        [AvaloniaFact]
        public void EntryOffset_BesideEntryWithNoEntry_IsZero()
        {
            var offset = PopupPlaceRules.Of(PopupPlace.BesideEntry).EntryOffset(null, new Border(), new Size(100, 80), new Thickness(4));

            Assert.Equal(0, offset);
        }
    }
}
