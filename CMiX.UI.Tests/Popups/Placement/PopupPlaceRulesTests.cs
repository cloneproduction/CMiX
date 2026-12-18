// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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
    }
}
