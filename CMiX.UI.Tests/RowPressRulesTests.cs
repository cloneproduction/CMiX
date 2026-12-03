// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Rows;
using Xunit;

namespace CMiX.UI.Tests
{
    public class RowPressRulesTests
    {
        [Theory]
        [InlineData(RowPart.Disclosure, true)]
        [InlineData(RowPart.KindIcon, false)]
        [InlineData(RowPart.Name, false)]
        [InlineData(RowPart.Empty, false)]
        [InlineData(RowPart.Toggle, false)]
        public void ClickOpensAndCloses_EachPart_OpensAndClosesOnTheDisclosureOnly(RowPart part, bool opensAndCloses)
        {
            Assert.Equal(opensAndCloses, RowPressRules.ClickOpensAndCloses(part));
        }

        [Theory]
        [InlineData(RowPart.Disclosure, false)]
        [InlineData(RowPart.KindIcon, true)]
        [InlineData(RowPart.Name, false)]
        [InlineData(RowPart.Empty, true)]
        [InlineData(RowPart.Toggle, false)]
        public void DoubleClickOpensAndCloses_EachPart_OpensAndClosesOnTheIconAndTheEmptyArea(RowPart part, bool opensAndCloses)
        {
            Assert.Equal(opensAndCloses, RowPressRules.DoubleClickOpensAndCloses(part));
        }

        [Theory]
        [InlineData(RowPart.Disclosure, false)]
        [InlineData(RowPart.KindIcon, false)]
        [InlineData(RowPart.Name, true)]
        [InlineData(RowPart.Empty, true)]
        [InlineData(RowPart.Toggle, false)]
        public void ClickSelects_EachPart_SelectsOnTheNameAndTheEmptyArea(RowPart part, bool selects)
        {
            Assert.Equal(selects, RowPressRules.ClickSelects(part));
        }

        [Theory]
        [InlineData(RowPart.Disclosure, false)]
        [InlineData(RowPart.KindIcon, false)]
        [InlineData(RowPart.Name, true)]
        [InlineData(RowPart.Empty, true)]
        [InlineData(RowPart.Toggle, false)]
        public void DragMoves_EachPart_MovesFromTheNameAndTheEmptyArea(RowPart part, bool moves)
        {
            Assert.Equal(moves, RowPressRules.DragMoves(part));
        }
    }
}
