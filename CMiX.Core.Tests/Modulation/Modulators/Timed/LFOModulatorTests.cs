// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

public class LFOModulatorTests
{
    private static LFOModulator Create() =>
        (LFOModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(LFOModulator));

    private static LFOModulator CreateOn(FakeAnimatedDouble clock)
    {
        var modulator = Create();
        modulator.AnimatedDouble = clock;
        return modulator;
    }

    [Fact]
    public void Create_ANewModulator_PlaysATriangleOnOneBeatWithNoPhase()
    {
        var modulator = Create();

        Assert.Equal(WaveType.Triangle, modulator.WaveType.Value);
        Assert.Equal(0f, modulator.Phase.Value);
        Assert.Equal(0, modulator.BeatIndex.Value);
        Assert.Equal(0f, modulator.Center.Value);
        Assert.Equal(1f, modulator.Width.Value);
        Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
        Assert.Equal(1f, modulator.Timing.Seconds.Value);
    }

    [Fact]
    public void Model_New_HoldsTheDefaultsOfTheLFO()
    {
        var model = new LFOModulatorModel();

        Assert.Equal(WaveType.Triangle, model.WaveType.Value);
        Assert.Equal(0f, model.Phase.Value);
        Assert.Equal(0, model.BeatIndex.Value);
        Assert.Equal(0f, model.Center.Value);
        Assert.Equal(1f, model.Width.Value);
        Assert.Equal(Timebase.Beats, model.Timing.Timebase.Value);
        Assert.NotNull(model.Easing);
        Assert.NotNull(model.Quantize);
    }

    [Fact]
    public void Outputs_OfAnLFO_AreValueCyclesAndGate()
    {
        Assert.Equal(["Value", "Cycles", "Gate"], Create().Outputs.Select(output => output.Name));
    }

    [Fact]
    public void PlayheadAt_InBeatsWithAPhase_IsThePhaseOfTheBeatPlusThePhaseWrapped()
    {
        var modulator = CreateOn(new FakeAnimatedDouble { Phase = 0.75 });
        modulator.Phase.Value = 0.5f;

        Assert.Equal(0.25, modulator.PlayheadAt(1250), 6);
    }

    [Fact]
    public void PlayheadAt_InSecondsWithAPhase_WrapsTheTimeOnTheSecondsAndAddsThePhase()
    {
        var modulator = CreateOn(new FakeAnimatedDouble());
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        modulator.Timing.Seconds.Value = 2;
        modulator.Phase.Value = 0.25f;

        Assert.Equal(0.75, modulator.PlayheadAt(3000), 6);
    }

    [Theory]
    [InlineData(1.25f)]
    [InlineData(-0.75f)]
    public void PlayheadAt_WithAPhaseOutsideZeroToOne_IsThePlayheadOfTheWrappedPhase(float phase)
    {
        var modulator = CreateOn(new FakeAnimatedDouble { Phase = 0.5 });
        modulator.Phase.Value = phase;

        Assert.Equal(0.75, modulator.PlayheadAt(1250), 6);
    }

    [Fact]
    public void PlayheadAt_InBeatsWithNoClock_IsNaN()
    {
        var modulator = Create();
        modulator.AnimatedDouble = null;

        Assert.True(double.IsNaN(modulator.PlayheadAt(1000)));
    }
}
