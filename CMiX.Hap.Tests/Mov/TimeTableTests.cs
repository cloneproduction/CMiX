// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Tests.Mov;

public class TimeTableTests
{
    private static readonly TimeEntry[] Constant = [new TimeEntry(10, 512)];

    // 3 samples of 1000 ticks, then 2 samples of 500 ticks.
    private static readonly TimeEntry[] Variable = [new TimeEntry(3, 1000), new TimeEntry(2, 500)];

    [Fact]
    public void FromEntries_OneEntry_GivesTheCountAndTheTotalTicks()
    {
        var table = TimeTable.FromEntries(Constant);

        Assert.Equal(10, table.SampleCount);
        Assert.Equal(5120, table.TotalTicks);
    }

    // The stts atom holds 32 bit counts and deltas. The first case is past the 64 bit range, the second case is in
    // the range and past the half of it, the third case is past the range as a sum.
    [Theory]
    [InlineData(4294967295, 4294967295, 1)]
    [InlineData(2147483648, 4294967295, 1)]
    [InlineData(1073741824, 4294967295, 3)]
    public void FromEntries_TotalTicksPastTheLimit_ThrowsTheFormatError(long sampleCount, long sampleDelta, int entryCount)
    {
        var entries = Enumerable.Repeat(new TimeEntry(sampleCount, sampleDelta), entryCount).ToArray();

        var error = Assert.Throws<MovFormatException>(() => TimeTable.FromEntries(entries));

        Assert.Equal("The duration of a track is too long.", error.Message);
    }

    [Fact]
    public void FromEntries_TotalTicksAtTheLimit_GivesTheTotalTicks()
    {
        var table = TimeTable.FromEntries([new TimeEntry(1, TimeTable.MaxTotalTicks)]);

        Assert.Equal(long.MaxValue / 2, table.TotalTicks);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(511, 0)]
    [InlineData(512, 1)]
    [InlineData(5119, 9)]
    public void SampleAtTicks_OneEntry_GivesTheSampleThatPlays(long ticks, long sample)
    {
        Assert.Equal(sample, TimeTable.FromEntries(Constant).SampleAtTicks(ticks));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2999, 2)]
    [InlineData(3000, 3)]
    [InlineData(3499, 3)]
    [InlineData(3500, 4)]
    [InlineData(3999, 4)]
    public void SampleAtTicks_SeveralEntries_GivesTheSampleThatPlays(long ticks, long sample)
    {
        Assert.Equal(sample, TimeTable.FromEntries(Variable).SampleAtTicks(ticks));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2000)]
    [InlineData(3, 3000)]
    [InlineData(4, 3500)]
    [InlineData(5, 4000)]
    public void TicksOfSample_SeveralEntries_GivesTheStartOfTheSample(long sample, long ticks)
    {
        Assert.Equal(ticks, TimeTable.FromEntries(Variable).TicksOfSample(sample));
    }

    [Fact]
    public void TicksOfSample_EverySample_GoesBackToTheSameSample()
    {
        var table = TimeTable.FromEntries(Variable);

        for (long sample = 0; sample < table.SampleCount; sample++)
            Assert.Equal(sample, table.SampleAtTicks(table.TicksOfSample(sample)));
    }

    [Fact]
    public void DurationOfSample_SeveralEntries_GivesTheDeltaOfItsEntry()
    {
        var table = TimeTable.FromEntries(Variable);

        Assert.Equal(1000, table.DurationOfSample(2));
        Assert.Equal(500, table.DurationOfSample(4));
    }

    [Fact]
    public void SampleAtTicks_TickAtOrPastTheEnd_GivesTheLastSample()
    {
        var table = TimeTable.FromEntries(Variable);

        Assert.Equal(4, table.SampleAtTicks(table.TotalTicks));
        Assert.Equal(4, table.SampleAtTicks(table.TotalTicks + 10000));
    }

    [Fact]
    public void SampleAtTicks_NegativeTick_GivesTheFirstSample()
    {
        Assert.Equal(0, TimeTable.FromEntries(Variable).SampleAtTicks(-1));
    }

    [Fact]
    public void SampleAtTicks_EntryWithNoSample_IsSkipped()
    {
        var table = TimeTable.FromEntries([new TimeEntry(2, 100), new TimeEntry(0, 50), new TimeEntry(2, 200)]);

        Assert.Equal(2, table.SampleAtTicks(200));
        Assert.Equal(200, table.TicksOfSample(2));
        Assert.Equal(200, table.DurationOfSample(2));
    }

    [Fact]
    public void TicksOfSample_SamplePastTheEnd_Throws()
    {
        var table = TimeTable.FromEntries(Constant);

        Assert.Equal(table.TotalTicks, table.TicksOfSample(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => table.TicksOfSample(11));
    }
}
