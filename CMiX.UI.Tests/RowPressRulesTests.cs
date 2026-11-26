// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Rows;
using Xunit;

namespace CMiX.UI.Tests
{
    public class RowPressRulesTests
    {
        [Theory]
        [InlineData(RowHeaderPart.Disclosure, true)]
        [InlineData(RowHeaderPart.KindIcon, true)]
        [InlineData(RowHeaderPart.Name, false)]
        [InlineData(RowHeaderPart.Empty, true)]
        [InlineData(RowHeaderPart.Toggle, false)]
        public void ClickOpensAndCloses_EachPart_OpensAndClosesOnTheDisclosureTheIconAndTheEmptyArea(RowHeaderPart part, bool opensAndCloses)
        {
            Assert.Equal(opensAndCloses, RowPressRules.ClickOpensAndCloses(part));
        }

        [Theory]
        [InlineData(RowHeaderPart.Disclosure, false)]
        [InlineData(RowHeaderPart.KindIcon, false)]
        [InlineData(RowHeaderPart.Name, true)]
        [InlineData(RowHeaderPart.Empty, true)]
        [InlineData(RowHeaderPart.Toggle, false)]
        public void ClickSelects_EachPart_SelectsOnTheNameAndTheEmptyArea(RowHeaderPart part, bool selects)
        {
            Assert.Equal(selects, RowPressRules.ClickSelects(part));
        }

        [Theory]
        [InlineData(RowHeaderPart.Disclosure, false)]
        [InlineData(RowHeaderPart.KindIcon, false)]
        [InlineData(RowHeaderPart.Name, true)]
        [InlineData(RowHeaderPart.Empty, false)]
        [InlineData(RowHeaderPart.Toggle, false)]
        public void DoubleClickRenames_EachPart_RenamesOnTheNameOnly(RowHeaderPart part, bool renames)
        {
            Assert.Equal(renames, RowPressRules.DoubleClickRenames(part));
        }

        [Theory]
        [InlineData(RowHeaderPart.Disclosure, false)]
        [InlineData(RowHeaderPart.KindIcon, false)]
        [InlineData(RowHeaderPart.Name, true)]
        [InlineData(RowHeaderPart.Empty, true)]
        [InlineData(RowHeaderPart.Toggle, false)]
        public void DragMoves_EachPart_MovesFromTheNameAndTheEmptyArea(RowHeaderPart part, bool moves)
        {
            Assert.Equal(moves, RowPressRules.DragMoves(part));
        }
    }
}
