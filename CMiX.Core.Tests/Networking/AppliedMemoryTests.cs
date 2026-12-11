// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using Xunit;

namespace CMiX.Core.Tests.Networking
{
    public class AppliedMemoryTests
    {
        [Fact]
        public void IsDuplicate_AfterAThousandAndOneIds_HasDroppedOnlyTheOldest()
        {
            var memory = new AppliedMemory();
            var ids = Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid()).ToList();

            Assert.All(ids, id => Assert.False(memory.IsDuplicate(id)));

            Assert.All(ids.Skip(1), id => Assert.True(memory.IsDuplicate(id)));
            Assert.False(memory.IsDuplicate(ids[0]));
        }

        [Fact]
        public void IsDuplicate_AfterForget_KnowsNoId()
        {
            var memory = new AppliedMemory();
            var id = Guid.NewGuid();
            memory.IsDuplicate(id);

            memory.Forget();

            Assert.False(memory.IsDuplicate(id));
            Assert.True(memory.IsDuplicate(id));
        }
    }
}
