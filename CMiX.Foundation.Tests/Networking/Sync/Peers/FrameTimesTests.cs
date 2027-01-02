// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Sync.Peers;
using Xunit;

namespace CMiX.Foundation.Tests.Networking.Sync.Peers;

public class FrameTimesTests
{
    // The clock has 60000 ticks in one second.
    private const long Second = 60_000;
    private const long GoodFrame = 1000;
    private const long SlowFrame = 5400;

    private const double GoodFrameMs = 1000 / 60.0;

    private readonly FakeTimeProvider _time = new() { Now = 5000 };
    private readonly FrameTimes _frames;

    public FrameTimesTests() => _frames = new FrameTimes(_time);

    private void CountFrameAfter(long ticks)
    {
        _time.Now += ticks;
        _frames.CountFrame();
    }

    private void CountGoodFrames(int count)
    {
        for (var i = 0; i < count; i++)
            CountFrameAfter(GoodFrame);
    }

    private FrameNumbers ReadAfter(long ticks)
    {
        _time.Now += ticks;
        return _frames.Read();
    }

    private static void AssertNumbers(double framesPerSecond, double slowestFrame, FrameNumbers numbers)
    {
        Assert.NotNull(numbers.FramesPerSecond);
        Assert.NotNull(numbers.SlowestFrame);
        Assert.Equal(framesPerSecond, numbers.FramesPerSecond.Value, 0.001);
        Assert.Equal(slowestFrame, numbers.SlowestFrame.Value, 0.001);
    }

    [Fact]
    public void Read_OfSixtyFramesInEachSecond_GivesSixty()
    {
        _frames.CountFrame();

        for (var period = 1; period <= 2; period++)
        {
            CountGoodFrames(120);
            AssertNumbers(60, GoodFrameMs, _frames.Read());
        }
    }

    [Fact]
    public void Read_WithOneSlowFrame_GivesItOnlyInItsPeriod()
    {
        _frames.CountFrame();
        CountGoodFrames(59);
        CountFrameAfter(SlowFrame);
        CountGoodFrames(60);

        var seconds = (119 * GoodFrame + SlowFrame) / (double)Second;
        AssertNumbers(120 / seconds, 90, _frames.Read());

        CountGoodFrames(120);
        AssertNumbers(60, GoodFrameMs, _frames.Read());
    }

    [Fact]
    public void Read_InAHang_GivesAGrowingFrameUntilTheNextFrame()
    {
        _frames.CountFrame();
        CountGoodFrames(120);
        _frames.Read();

        AssertNumbers(0, 2000, ReadAfter(2 * Second));
        AssertNumbers(0, 4000, ReadAfter(2 * Second));

        // The hang ends one second later. Its whole length is in the period where it ends.
        CountFrameAfter(Second);
        CountGoodFrames(60);
        AssertNumbers(30.5, 5000, _frames.Read());

        CountGoodFrames(120);
        AssertNumbers(60, GoodFrameMs, _frames.Read());
    }

    [Fact]
    public void Read_TooEarlyTwoTimes_GivesTheLastNumbersAndKeepsThePeriod()
    {
        _frames.CountFrame();
        CountGoodFrames(120);
        var last = _frames.Read();

        CountFrameAfter(SlowFrame);
        Assert.Equal(last, _frames.Read());
        CountFrameAfter(GoodFrame);
        Assert.Equal(last, _frames.Read());

        // The period holds all its frames, also those before the early reads.
        CountFrameAfter(Second - SlowFrame - GoodFrame);
        AssertNumbers(3, (Second - SlowFrame - GoodFrame) * 1000.0 / Second, _frames.Read());
    }

    [Theory]
    [InlineData(Second / 2 - 1, false)]
    [InlineData(Second / 2, true)]
    public void Read_AfterHalfASecond_StartsANewPeriod(long ticks, bool isNew)
    {
        _frames.CountFrame();
        CountGoodFrames(120);
        var last = _frames.Read();

        Assert.Equal(isNew, ReadAfter(ticks) != last);
    }

    [Fact]
    public void Read_WithNoFrameEver_GivesNoNumbers()
    {
        for (var read = 1; read <= 2; read++)
            Assert.Equal(new FrameNumbers(null, null), ReadAfter(2 * Second));
    }

    // A long start of the engine is not a slow frame.
    [Fact]
    public void Read_AfterTheFirstFrame_CountsFromThatFrame()
    {
        ReadAfter(10 * Second);
        CountFrameAfter(10 * Second);

        Assert.Equal(new FrameNumbers(null, null), _frames.Read());

        CountGoodFrames(60);
        AssertNumbers(60, GoodFrameMs, _frames.Read());
    }

    [Fact]
    public void Read_InAHangAfterTheFirstFrame_GivesZeroFrames()
    {
        _frames.CountFrame();

        AssertNumbers(0, 2000, ReadAfter(2 * Second));
    }

    [Fact]
    public void CountFrame_OnTheMainLoop_AllocatesNothing()
    {
        var frames = new FrameTimes(TimeProvider.System);
        for (var i = 0; i < 100; i++)
            frames.CountFrame();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            frames.CountFrame();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    // Each read comes one second after the last, so its frames per second are the frames that it counted.
    [Fact]
    public async Task Read_OnAnotherThread_LosesNoFrame()
    {
        const int count = 200_000;
        _frames.CountFrame();

        var counting = Task.Run(() =>
        {
            for (var i = 0; i < count; i++)
                _frames.CountFrame();
        });

        var total = 0.0;
        while (!counting.IsCompleted)
            total += ReadAfter(Second).FramesPerSecond.Value;
        await counting;
        total += ReadAfter(Second).FramesPerSecond.Value;

        Assert.Equal(count, total);
    }
}
