// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The tests give the time of each reading, so no test waits. The interval is the one of the application.
public class EngineLatenessTests
{
    private static readonly TimeSpan Interval = SyncTimings.Default.StoreCheckInterval;
    private static readonly TimeSpan Limit = 2 * Interval;
    private static readonly TimeSpan Start = TimeSpan.Zero;

    private readonly EngineLateness lateness = new(SyncTimings.Default);

    // The age of the engine under test at its last reading, as its line keeps it.
    private TimeSpan lastAge;

    // The stream of a long drag: one edit each millisecond, so the position is the time.
    private static StreamPosition DragAt(TimeSpan time) => At((long)time.TotalMilliseconds);

    private static StreamPosition At(long milliseconds) => new(milliseconds, 0);

    // One reading, with one engine that the Studio saw at the start.
    private bool Read(StreamPosition tail, StreamPosition engine, TimeSpan time)
    {
        lateness.AddReading(tail, time);
        var age = lateness.AgeOf(engine, Start);
        var isLate = lateness.IsLate(lastAge, age);
        lastAge = age;
        lateness.RemoveUpTo(engine);
        return isLate;
    }

    // The two loops drift, so the key has each age from zero to one interval. The engine applies an edit after 100 ms.
    [Fact]
    public void IsLate_OfAGoodEngineDuringALongDrag_IsNeverTrue()
    {
        var readEvery = Interval + TimeSpan.FromMilliseconds(3);
        var writeEvery = Interval + TimeSpan.FromMilliseconds(10);
        var applyTime = TimeSpan.FromMilliseconds(100);
        var ages = new List<TimeSpan>();

        for (var number = 1; number <= 5000; number++)
        {
            var time = number * readEvery;
            var written = Math.Floor(time / writeEvery) * writeEvery;
            var applied = written - applyTime;
            if (applied < TimeSpan.Zero)
                applied = TimeSpan.Zero;

            Assert.False(Read(DragAt(time), DragAt(applied), time), $"reading {number}");
            ages.Add(lastAge);
        }

        // The drag shows the worst step, and it is one reading.
        Assert.Equal(readEvery, ages.Max());
    }

    // The key is 2 s old at each reading, and 2 s more at two of them.
    [Fact]
    public void IsLate_WithOneKeyThatComesLate_IsFalse()
    {
        var readEvery = Interval + TimeSpan.FromMilliseconds(3);
        var above = 0;

        for (var number = 3; number <= 40; number++)
        {
            var time = number * readEvery;
            var keyAge = Interval + TimeSpan.FromMilliseconds(100);
            if (number is 10 or 20)
                keyAge += Interval;

            Assert.False(Read(DragAt(time), DragAt(time - keyAge), time), $"reading {number}");
            if (lastAge > Limit)
                above++;
        }

        Assert.Equal(2, above);
    }

    [Fact]
    public void IsLate_OfAnEngineThatStops_IsTrueAfterTheLimitUntilItCatchesUp()
    {
        for (var round = 0; round < 2; round++)
        {
            var first = round * 100;
            var stopped = DragAt(first * Interval);
            Assert.False(Read(stopped, stopped, first * Interval));

            // The first tail above the engine comes at reading 1. Its age is above the limit at readings 4 and 5.
            for (var number = 1; number <= 30; number++)
            {
                var time = (first + number) * Interval;
                var isLate = Read(DragAt(time), stopped, time);

                Assert.Equal((number - 1) * Interval, lastAge);
                Assert.Equal(number >= 5, isLate);
            }

            var end = (first + 31) * Interval;
            Assert.False(Read(DragAt(end), DragAt(end), end));
            Assert.Equal(TimeSpan.Zero, lastAge);
        }
    }

    [Fact]
    public void AgeOf_AfterOneHourWithNoEdit_CountsFromTheEdit()
    {
        var readings = (int)(TimeSpan.FromHours(1) / Interval);
        for (var number = 0; number < readings; number++)
        {
            Assert.False(Read(At(1), At(1), number * Interval));
            Assert.Equal(TimeSpan.Zero, lastAge);
        }

        Assert.False(Read(At(2), At(1), readings * Interval));
        Assert.Equal(TimeSpan.Zero, lastAge);
        Assert.False(Read(At(2), At(1), (readings + 1) * Interval));
        Assert.Equal(Interval, lastAge);
        Assert.False(Read(At(2), At(2), (readings + 2) * Interval));
        Assert.Equal(TimeSpan.Zero, lastAge);
    }

    // The position in the stream is one hour old when the engine starts.
    [Fact]
    public void AgeOf_AnEngineThatStartsAtZero_CountsFromTheTimeItWasFirstSeen()
    {
        var firstSeen = TimeSpan.FromHours(1);
        lateness.AddReading(At(1), Start);

        for (var number = 0; number < 3; number++)
        {
            var time = firstSeen + number * Interval;
            lateness.AddReading(At(1), time);

            Assert.Equal(number * Interval, lateness.AgeOf(StreamPosition.Zero, firstSeen));
        }
    }

    [Fact]
    public void AgeOf_AnEngineAtOrAboveTheTail_IsZero()
    {
        lateness.AddReading(At(5), Start);
        lateness.AddReading(At(5), TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.Zero, lateness.AgeOf(At(5), Start));
        Assert.Equal(TimeSpan.Zero, lateness.AgeOf(At(6), Start));
    }

    [Fact]
    public void AgeOf_WithNoReading_IsZero()
    {
        Assert.Equal(TimeSpan.Zero, lateness.AgeOf(StreamPosition.Zero, Start));
        lateness.RemoveUpTo(StreamPosition.Zero);
    }

    // The engine is far behind the old stream. The new stream has lower positions.
    [Fact]
    public void AddReading_WithATailThatGoesBackTwoTimes_ForgetsTheOldTails()
    {
        var number = 0;
        foreach (var tail in new[] { 1000, 100, 10 })
        {
            // No engine is late from the times of the old stream.
            lateness.AddReading(At(tail), number * Interval);
            Assert.Equal(TimeSpan.Zero, lateness.AgeOf(StreamPosition.Zero, Start));
            Assert.Equal(TimeSpan.Zero, lateness.AgeOf(At(tail), Start));

            lateness.AddReading(At(tail + 1), (number + 5) * Interval);
            Assert.Equal(5 * Interval, lateness.AgeOf(StreamPosition.Zero, Start));
            Assert.Equal(TimeSpan.Zero, lateness.AgeOf(At(tail), Start));
            number += 10;
        }
    }

    [Fact]
    public void AddReading_WithTheSameTail_KeepsOneTime()
    {
        lateness.AddReading(At(1), Start);
        for (var number = 1; number <= EngineLateness.MaxTails + 100; number++)
            lateness.AddReading(At(2), number * Interval);

        // A second entry for the same tail would push the first one out.
        Assert.Equal((EngineLateness.MaxTails + 100) * Interval, lateness.AgeOf(StreamPosition.Zero, Start));
    }

    [Fact]
    public void AddReading_AboveTheLimitOfTheMemory_GivesTheAgeOfTheOldestTail()
    {
        var last = EngineLateness.MaxTails + 100;
        for (var number = 1; number <= last; number++)
            lateness.AddReading(At(number), number * Interval);

        var oldest = (EngineLateness.MaxTails - 1) * Interval;
        Assert.Equal(oldest, lateness.AgeOf(StreamPosition.Zero, Start));
        Assert.Equal(oldest, lateness.AgeOf(At(50), Start));
        Assert.Equal(Interval, lateness.AgeOf(At(last - 2), Start));
    }

    [Fact]
    public void RemoveUpTo_TheLowestEngine_KeepsTheAgeOfEachEngine()
    {
        for (var number = 1; number <= 10; number++)
            lateness.AddReading(At(number), number * Interval);

        lateness.RemoveUpTo(At(4));

        Assert.Equal(5 * Interval, lateness.AgeOf(At(4), Start));
        Assert.Equal(1 * Interval, lateness.AgeOf(At(8), Start));
        // The tails 1 to 4 are gone, so the oldest one left counts.
        Assert.Equal(5 * Interval, lateness.AgeOf(StreamPosition.Zero, Start));
    }

    [Fact]
    public void RemoveUpTo_TheTail_KeepsTheTail()
    {
        lateness.AddReading(At(9), Start);
        lateness.AddReading(At(10), Interval);
        lateness.RemoveUpTo(At(10));

        // The same tail stays one entry, and a lower one still empties the memory.
        lateness.AddReading(At(10), 3 * Interval);
        Assert.Equal(2 * Interval, lateness.AgeOf(StreamPosition.Zero, Start));
        lateness.AddReading(At(5), 4 * Interval);
        Assert.Equal(TimeSpan.Zero, lateness.AgeOf(StreamPosition.Zero, Start));
    }
}
