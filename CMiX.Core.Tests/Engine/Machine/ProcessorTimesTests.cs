// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;
using CMiX.Core.Engine.Machine;

namespace CMiX.Core.Tests.Engine.Machine;

public class ProcessorTimesTests
{
    private static readonly ProcessorTimes Earlier = new(Idle: 5000, Kernel: 7000, User: 3000);

    // In 1000 units of time. The kernel time includes the idle time.
    [Theory]
    [InlineData(1000, 1000, 0, 0)]
    [InlineData(500, 700, 300, 50)]
    [InlineData(0, 400, 600, 100)]
    [InlineData(1001, 1000, 0, 0)]
    public void BusyPercentSince_AnEarlierRead_IsThePartThatIsNotIdle(long idle, long kernel, long user, double expected)
    {
        var now = new ProcessorTimes(Earlier.Idle + idle, Earlier.Kernel + kernel, Earlier.User + user);

        Assert.Equal(expected, now.BusyPercentSince(Earlier));
    }

    [Fact]
    public void BusyPercentSince_TheSameTimes_IsMissing()
    {
        Assert.Null(Earlier.BusyPercentSince(Earlier));
    }
}
