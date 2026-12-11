// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Entries;
using Xunit;

namespace CMiX.UI.Tests.Entries
{
    public class EntryPressRulesTests
    {
        [Theory]
        [InlineData(EntryPart.Disclosure, true)]
        [InlineData(EntryPart.KindIcon, false)]
        [InlineData(EntryPart.Name, false)]
        [InlineData(EntryPart.Empty, false)]
        [InlineData(EntryPart.Toggle, false)]
        public void ClickOpensAndCloses_EachPart_OpensAndClosesOnTheDisclosureOnly(EntryPart part, bool opensAndCloses)
        {
            Assert.Equal(opensAndCloses, EntryPressRules.ClickOpensAndCloses(part));
        }

        [Theory]
        [InlineData(EntryPart.Disclosure, false)]
        [InlineData(EntryPart.KindIcon, true)]
        [InlineData(EntryPart.Name, false)]
        [InlineData(EntryPart.Empty, true)]
        [InlineData(EntryPart.Toggle, false)]
        public void DoubleClickOpensAndCloses_EachPart_OpensAndClosesOnTheIconAndTheEmptyArea(EntryPart part, bool opensAndCloses)
        {
            Assert.Equal(opensAndCloses, EntryPressRules.DoubleClickOpensAndCloses(part));
        }

        [Theory]
        [InlineData(EntryPart.Disclosure, false)]
        [InlineData(EntryPart.KindIcon, false)]
        [InlineData(EntryPart.Name, true)]
        [InlineData(EntryPart.Empty, true)]
        [InlineData(EntryPart.Toggle, false)]
        public void ClickSelects_EachPart_SelectsOnTheNameAndTheEmptyArea(EntryPart part, bool selects)
        {
            Assert.Equal(selects, EntryPressRules.ClickSelects(part));
        }

        [Theory]
        [InlineData(EntryPart.Disclosure, false)]
        [InlineData(EntryPart.KindIcon, false)]
        [InlineData(EntryPart.Name, true)]
        [InlineData(EntryPart.Empty, true)]
        [InlineData(EntryPart.Toggle, false)]
        public void DragMoves_EachPart_MovesFromTheNameAndTheEmptyArea(EntryPart part, bool moves)
        {
            Assert.Equal(moves, EntryPressRules.DragMoves(part));
        }
    }
}
