// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Tempo;

public class TimingTests
{
    private static Timing Create() =>
        (Timing)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Timing));

    [Fact]
    public void Create_ANewTiming_IsOneBeatOrOneSecond()
    {
        var timing = Create();

        Assert.Equal(Timebase.Beats, timing.Timebase.Value);
        Assert.Equal(1.0f, timing.Seconds.Value);
    }

    [Fact]
    public void LoopPhaseAt_Beats_IsThePhaseOfTheBeat()
    {
        var timing = Create();

        Assert.Equal(0.25, timing.LoopPhaseAt(new FakeAnimatedDouble { Phase = 0.25 }, 1250), 6);
    }

    [Fact]
    public void LoopPhaseAt_Seconds_WrapsTheTimeSinceTheStartOnTheSeconds()
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = 2;

        Assert.Equal(0.5, timing.LoopPhaseAt(new FakeAnimatedDouble { Phase = 0.25 }, 3000), 6);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void LoopPhaseAt_SecondsNotPositive_IsNaN(float seconds)
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = seconds;

        Assert.True(double.IsNaN(timing.LoopPhaseAt(new FakeAnimatedDouble(), 3000)));
    }

    [Fact]
    public void LoopPhaseAt_BeatsWithNoBeat_IsNaN()
    {
        var timing = Create();

        Assert.True(double.IsNaN(timing.LoopPhaseAt(null, 3000)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1250, 7)]
    public void LoopsAt_Beats_IsTheLoopsOfTheBeat(double sinceStart, int loops)
    {
        var timing = Create();

        Assert.Equal(loops, timing.LoopsAt(new FakeAnimatedDouble { Loops = loops }, sinceStart));
    }

    [Theory]
    [InlineData(1999, 0)]
    [InlineData(2000, 1)]
    [InlineData(5000, 2)]
    public void LoopsAt_Seconds_CountsTheSecondsSinceTheStart(double sinceStart, int loops)
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = 2;

        Assert.Equal(loops, timing.LoopsAt(null, sinceStart));
    }

    [Fact]
    public void LoopsAt_SecondsAtTheEdgeOfALoop_AgreesWithLoopPhaseAt()
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = 2;

        Assert.Equal(1, timing.LoopsAt(null, 2000));
        Assert.Equal(0, timing.LoopPhaseAt(null, 2000), 6);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void LoopsAt_SecondsNotPositive_IsZero(float seconds)
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = seconds;

        Assert.Equal(0, timing.LoopsAt(new FakeAnimatedDouble(), 3000));
    }

    [Fact]
    public void LoopsAt_BeatsWithNoBeat_IsZero()
    {
        var timing = Create();

        Assert.Equal(0, timing.LoopsAt(null, 3000));
    }

    [Fact]
    public void LengthMilliseconds_SecondsWithNoBeat_IsTheSecondsInMilliseconds()
    {
        var timing = Create();
        timing.Timebase.Value = Timebase.Seconds;
        timing.Seconds.Value = 2;

        Assert.Equal(2000, timing.LengthMilliseconds(null), 6);
    }
}
