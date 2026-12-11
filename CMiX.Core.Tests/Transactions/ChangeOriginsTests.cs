// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Transactions;
using Xunit;

namespace CMiX.Core.Tests.Transactions
{
    public class ChangeOriginsTests
    {
        [Fact]
        public void Current_WithNoScope_IsUser()
        {
            Assert.Equal(ChangeOrigin.User, new ChangeOrigins().Current);
        }

        [Fact]
        public void Enter_InAnotherScope_GivesTheInnerOriginUntilItEnds()
        {
            var origins = new ChangeOrigins();

            using (origins.Enter(ChangeOrigin.Peer))
            {
                using (origins.Enter(ChangeOrigin.Load))
                    Assert.Equal(ChangeOrigin.Load, origins.Current);

                Assert.Equal(ChangeOrigin.Peer, origins.Current);
            }

            Assert.Equal(ChangeOrigin.User, origins.Current);
        }

        [Fact]
        public void Dispose_Twice_KeepsTheOuterOrigin()
        {
            var origins = new ChangeOrigins();
            using var outer = origins.Enter(ChangeOrigin.Peer);
            var inner = origins.Enter(ChangeOrigin.Load);

            inner.Dispose();
            inner.Dispose();

            Assert.Equal(ChangeOrigin.Peer, origins.Current);
        }

        [Fact]
        public void Dispose_OutOfOrder_TakesOutOnlyItself()
        {
            var origins = new ChangeOrigins();
            var outer = origins.Enter(ChangeOrigin.Peer);
            var inner = origins.Enter(ChangeOrigin.Load);

            outer.Dispose();
            Assert.Equal(ChangeOrigin.Load, origins.Current);

            inner.Dispose();
            Assert.Equal(ChangeOrigin.User, origins.Current);
        }

        [Theory]
        [InlineData(ChangeOrigin.User, true)]
        [InlineData(ChangeOrigin.History, false)]
        [InlineData(ChangeOrigin.Peer, false)]
        [InlineData(ChangeOrigin.Load, false)]
        public void RecordsUndo_OfEachOrigin_FollowsTheTable(ChangeOrigin origin, bool expected)
        {
            var origins = new ChangeOrigins();
            using var scope = origins.Enter(origin);

            Assert.Equal(expected, origins.RecordsUndo);
        }

        [Theory]
        [InlineData(ChangeOrigin.User, true)]
        [InlineData(ChangeOrigin.History, true)]
        [InlineData(ChangeOrigin.Peer, false)]
        [InlineData(ChangeOrigin.Load, false)]
        public void SendsMessages_OfEachOrigin_FollowsTheTable(ChangeOrigin origin, bool expected)
        {
            var origins = new ChangeOrigins();
            using var scope = origins.Enter(origin);

            Assert.Equal(expected, origins.SendsMessages);
        }
    }
}
