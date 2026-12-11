// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using Xunit;

namespace CMiX.Core.Tests.Factories
{
    public class UniqueNameRulesTests
    {
        [Fact]
        public void FirstFree_NothingUsed_StartsAtOne()
        {
            Assert.Equal("Base.001", UniqueNameRules.FirstFree("Base", _ => false));
        }

        [Fact]
        public void FirstFree_BareNameUsed_DoesNotReturnTheBareName()
        {
            var used = new HashSet<string> { "Base" };

            Assert.Equal("Base.001", UniqueNameRules.FirstFree("Base", used.Contains));
        }

        [Fact]
        public void FirstFree_FirstNumbersUsed_ReturnsTheNextNumber()
        {
            var used = new HashSet<string> { "Base.001", "Base.002" };

            Assert.Equal("Base.003", UniqueNameRules.FirstFree("Base", used.Contains));
        }

        [Fact]
        public void FirstFree_AGapInTheNumbers_FillsTheGap()
        {
            var used = new HashSet<string> { "Base.001", "Base.003" };

            Assert.Equal("Base.002", UniqueNameRules.FirstFree("Base", used.Contains));
        }
    }
}
