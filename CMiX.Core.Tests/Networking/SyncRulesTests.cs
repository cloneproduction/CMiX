// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using Xunit;

namespace CMiX.Core.Tests.Networking
{
    public class SyncRulesTests
    {
        [Theory]
        [InlineData(null, StoreData.Empty)]
        [InlineData(0, StoreData.Older)]
        [InlineData(SyncProtocol.Version - 1, StoreData.Older)]
        [InlineData(SyncProtocol.Version, StoreData.Same)]
        [InlineData(SyncProtocol.Version + 1, StoreData.Newer)]
        public void DataOf_AProtocol_IsTheDataOfTheStore(int? protocol, object expected)
            => Assert.Equal(expected, SyncRules.DataOf(protocol));

        // The positions are the milliseconds of an entry.
        [Theory]
        [InlineData(5, 4, 3, true)]
        [InlineData(5, 5, 3, true)]
        // The oldest entry is at the position or below it.
        [InlineData(5, 3, 3, false)]
        [InlineData(5, 2, 3, false)]
        // The snapshot is not ahead.
        [InlineData(3, 4, 3, false)]
        [InlineData(2, 4, 3, false)]
        // The stream is empty.
        [InlineData(5, null, 3, false)]
        public void HasGap_OfPositions_NeedsTheSnapshotAndTheOldestAhead(int snapshotId, int? oldest, int position, bool expected)
            => Assert.Equal(expected, SyncRules.HasGap(At(snapshotId), AtOrNull(oldest), At(position)));

        [Theory]
        [InlineData(2, 3, 3, true)]
        [InlineData(2, 3, 5, true)]
        [InlineData(2, 5, 3, true)]
        // The tail is at the lower position or above it.
        [InlineData(3, 3, 3, false)]
        [InlineData(3, 3, 5, false)]
        [InlineData(3, 5, 3, false)]
        [InlineData(4, 3, 3, false)]
        // The stream is empty.
        [InlineData(0, 3, 3, false)]
        [InlineData(0, 0, 0, false)]
        public void IsBehindTail_OfPositions_ComparesTheTailWithTheLowerOne(int tail, int positionAtRead, int position, bool expected)
            => Assert.Equal(expected, SyncRules.IsBehindTail(At(tail), At(positionAtRead), At(position)));

        private static StreamPosition At(int milliseconds) => new(milliseconds, 0);

        private static StreamPosition? AtOrNull(int? milliseconds)
        {
            if (!milliseconds.HasValue)
                return null;

            return At(milliseconds.Value);
        }
    }
}
