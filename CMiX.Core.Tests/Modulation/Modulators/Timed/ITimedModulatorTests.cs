// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

public class ITimedModulatorTests
{
    [Theory]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(RandomModulator))]
    [InlineData(typeof(StepModulator))]
    public void Timing_OfATimedModulator_IsTheTimingPartOfTheModulator(Type type)
    {
        var modulator = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        var timed = Assert.IsAssignableFrom<ITimedModulator>(modulator);
        Assert.NotNull(timed.Timing);
        Assert.Same(type.GetProperty(nameof(ITimedModulator.Timing))!.GetValue(modulator), timed.Timing);
    }

    [Theory]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(RandomModulator))]
    [InlineData(typeof(StepModulator))]
    public void ID_OfATimedModulator_IsTheIDOfTheModulator(Type type)
    {
        var modulator = (TimedModulatorBase)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);
        modulator.ID = Guid.NewGuid();

        ITimedModulator timed = modulator;

        Assert.Equal(modulator.ID, timed.ID);
    }

    [Theory]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(RandomModulator))]
    [InlineData(typeof(StepModulator))]
    public void FromModel_OfASavedTimedModulator_KeepsTheTiming(Type type)
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var saved = (TimedModulatorBase)factory.Create(type);
        saved.Timing.Timebase.Value = Timebase.Seconds;
        saved.Timing.Seconds.Value = 4f;
        var loaded = (TimedModulatorBase)factory.Create(type);

        loaded.FromModel(saved.ToModel());

        Assert.Equal(Timebase.Seconds, loaded.Timing.Timebase.Value);
        Assert.Equal(4f, loaded.Timing.Seconds.Value);
    }
}
