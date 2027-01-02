// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Engine.Machine;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Engine.Machine;

public class ProcessorWin32Tests
{
    [Fact]
    public async Task ReadTimes_OfThisMachine_GivesAPercentInItsRange()
    {
        var earlier = ProcessorWin32.ReadTimes();
        Assert.True(earlier.Idle > 0);
        Assert.True(earlier.Kernel >= earlier.Idle);
        Assert.True(earlier.User > 0);

        // Windows moves these times in steps of some milliseconds.
        double? percent = null;
        await SyncWaits.WaitUntilAsync(() => (percent = ProcessorWin32.ReadTimes().BusyPercentSince(earlier)) is not null);

        Assert.InRange(percent.Value, 0, 100);
    }
}
