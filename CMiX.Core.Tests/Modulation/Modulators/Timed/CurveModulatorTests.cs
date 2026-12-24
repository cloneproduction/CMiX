// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

public class CurveModulatorTests
{
    private static CurveModulator Create() =>
        (CurveModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CurveModulator));

    [Fact]
    public void Create_ANewModulator_PlaysTheTrianglePresetInLoopOnOneBeat()
    {
        var modulator = Create();

        Assert.Equal(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve, modulator.Curve.Value);
        Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
        Assert.Equal(0, modulator.BeatIndex.Value);
        Assert.Equal(0.0f, modulator.Center.Value);
        Assert.Equal(1.0f, modulator.Width.Value);
        Assert.Equal(Timebase.Beats, modulator.Timing.Timebase.Value);
        Assert.Equal(1.0f, modulator.Timing.Seconds.Value);
    }

    private static CurveModulator CreateOn(FakeAnimatedDouble clock)
    {
        var modulator = Create();
        modulator.AnimatedDouble = clock;
        return modulator;
    }

    [Fact]
    public void PlayheadAt_LoopOnBeats_IsThePhaseOfTheBeat()
    {
        var modulator = CreateOn(new FakeAnimatedDouble { Phase = 0.25 });

        Assert.Equal(0.25, modulator.PlayheadAt(1250), 6);
    }

    [Fact]
    public void PlayheadAt_LoopOnSeconds_WrapsTheTimeOnTheSeconds()
    {
        var modulator = CreateOn(new FakeAnimatedDouble());
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        modulator.Timing.Seconds.Value = 2;

        Assert.Equal(0.5, modulator.PlayheadAt(3000), 6);
    }

    [Fact]
    public void PlayheadAt_LoopAfterPlayAndResync_StaysOnTheBeat()
    {
        var clock = new FakeAnimatedDouble { Phase = 0.25, ElapsedMilliseconds = 1100 };
        var modulator = CreateOn(clock);

        modulator.Play.ClickCommand.Execute(null);
        modulator.MasterBeat.Resync.ClickCommand.Execute(null);

        Assert.Equal(0.25, modulator.PlayheadAt(1100), 6);
    }

    [Fact]
    public void PlayheadAt_OnceBeforePlay_IsAtTheEnd()
    {
        var modulator = CreateOn(new FakeAnimatedDouble());
        modulator.Mode.Value = CurvePlayMode.Once;

        Assert.Equal(1, modulator.PlayheadAt(1000));
    }

    [Fact]
    public void PlayheadAt_OnceAfterPlay_RunsOneLengthThenHoldsAtTheEnd()
    {
        var clock = new FakeAnimatedDouble();
        var modulator = CreateOn(clock);
        modulator.Mode.Value = CurvePlayMode.Once;
        clock.ElapsedMilliseconds = 1000;

        modulator.Play.ClickCommand.Execute(null);

        Assert.Equal(0, modulator.PlayheadAt(1000), 6);
        Assert.Equal(0.5, modulator.PlayheadAt(1250), 6);
        Assert.Equal(1, modulator.PlayheadAt(5000));
    }

    [Fact]
    public void PlayheadAt_OnceAtATimeBeforeThePlay_IsAtTheStart()
    {
        var clock = new FakeAnimatedDouble();
        var modulator = CreateOn(clock);
        modulator.Mode.Value = CurvePlayMode.Once;
        clock.ElapsedMilliseconds = 1000;
        modulator.Play.ClickCommand.Execute(null);

        Assert.Equal(0, modulator.PlayheadAt(0), 6);
    }

    [Fact]
    public void PlayheadAt_OncePlayedBeforeTheClockIsSet_RunsFromTheFirstTimeOfTheClock()
    {
        var modulator = Create();
        modulator.Mode.Value = CurvePlayMode.Once;
        Assert.Null(modulator.AnimatedDouble);

        modulator.Play.ClickCommand.Execute(null);
        modulator.AnimatedDouble = new FakeAnimatedDouble { ElapsedMilliseconds = 1000 };

        Assert.Equal(0, modulator.PlayheadAt(1000), 6);
        Assert.Equal(0.5, modulator.PlayheadAt(1250), 6);
    }

    [Fact]
    public void PlayInLoop_OnDifferentEnds_LinksTheEndsAndSetsLoopAsOneUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var modulator = (CurveModulator)provider.GetRequiredService<ControlFactory>().Create(typeof(CurveModulator));
        var undo = provider.GetRequiredService<UndoManager>();
        modulator.Curve.Value = Curve.Identity();
        modulator.PlayOnce();
        var steps = undo.StepCount;

        modulator.PlayInLoop();

        Assert.Equal(steps + 1, undo.StepCount);
        AssertPlays(modulator, CurvePlayMode.Loop, Curve.Flat(0f));
        for (var i = 0; i < 2; i++)
        {
            undo.Undo();
            AssertPlays(modulator, CurvePlayMode.Once, Curve.Identity());
            undo.Redo();
            AssertPlays(modulator, CurvePlayMode.Loop, Curve.Flat(0f));
        }
    }

    private static void AssertPlays(CurveModulator modulator, CurvePlayMode mode, Curve curve)
    {
        Assert.Equal(mode, modulator.Mode.Value);
        Assert.Equal(curve, modulator.Curve.Value);
    }

    [Fact]
    public void PlayInLoop_AlreadyInLoopWithEqualEnds_AddsNoUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var modulator = (CurveModulator)provider.GetRequiredService<ControlFactory>().Create(typeof(CurveModulator));
        var undo = provider.GetRequiredService<UndoManager>();
        var steps = undo.StepCount;

        modulator.PlayInLoop();

        Assert.Equal(steps, undo.StepCount);
    }

    [Fact]
    public void PlayOnce_OnACurve_KeepsTheCurve()
    {
        var modulator = Create();
        var curve = modulator.Curve.Value;

        modulator.PlayOnce();

        AssertPlays(modulator, CurvePlayMode.Once, curve);
    }

    [Fact]
    public void ToggleOnceCommand_ExecutedTwice_SetsOnceThenLoop()
    {
        var modulator = Create();

        modulator.ToggleOnceCommand.Execute(null);
        Assert.Equal(CurvePlayMode.Once, modulator.Mode.Value);

        modulator.ToggleOnceCommand.Execute(null);
        Assert.Equal(CurvePlayMode.Loop, modulator.Mode.Value);
    }

    [Fact]
    public void Reset_OfAChangedCurve_GivesTheTrianglePresetBack()
    {
        var modulator = Create();
        modulator.Curve.Value = Curve.Flat(0.5f);

        modulator.Curve.Reset();

        Assert.Equal(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve, modulator.Curve.Value);
    }

    [Fact]
    public void ValueWalker_OfACurveModulator_FindsTheCurveTheModeTheTimebaseAndTheSecondsOnce()
    {
        var paths = ValueWalker.Collect(Create()).Keys.ToList();

        Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Curve)}");
        Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Mode)}");
        Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Timing)}.{nameof(Timing.Timebase)}");
        Assert.Single(paths, path => path == $"{nameof(CurveModulator)}.{nameof(CurveModulator.Timing)}.{nameof(Timing.Seconds)}");
    }

    private const string ModelWithAnEasing = """
        {
          "$type": "CMiX.Core.Modulation.Modulators.CurveModulatorModel",
          "Curve": {
            "Value": {
              "Points": [
                { "X": 0, "Y": 0.5, "Shape": 1, "Bend": 0 },
                { "X": 1, "Y": 0.5, "Shape": 1, "Bend": 0 }
              ]
            }
          },
          "Mode": { "Value": 1 },
          "Play": {},
          "Timing": {
            "Timebase": { "Value": 1 },
            "Seconds": { "Value": 4 }
          },
          "Easing": {
            "IsEnabled": { "Value": true },
            "Transition": { "Value": 1 },
            "Mode": { "Value": 1 }
          },
          "BeatIndex": { "Value": 2 },
          "Center": { "Value": 0.25 },
          "Width": { "Value": 0.5 },
          "ID": "c0d2fac6-254b-4174-81ca-c3bd67b215f8",
          "Name": { "Value": "" },
          "Hidden": { "Value": false },
          "Solo": { "Value": false }
        }
        """;

    [Fact]
    public void FromModel_OfASavedModelWithAnEasing_KeepsTheOtherValues()
    {
        var modulator = Create();

        modulator.FromModel(JsonSerializer.Deserialize<IControlModel>(ModelWithAnEasing, ProjectSerializer.Options));

        Assert.Equal(2, modulator.Curve.Value.Points.Count);
        Assert.Equal(CurvePlayMode.Once, modulator.Mode.Value);
        Assert.Equal(Timebase.Seconds, modulator.Timing.Timebase.Value);
        Assert.Equal(4f, modulator.Timing.Seconds.Value);
        Assert.Equal(2, modulator.BeatIndex.Value);
        Assert.Equal(0.25f, modulator.Center.Value);
        Assert.Equal(0.5f, modulator.Width.Value);
    }

    [Fact]
    public void ClickCommand_OfPlay_RaisesTheClickEvent()
    {
        var modulator = Create();
        var count = 0;
        modulator.Play.Click += (s, e) => count++;

        modulator.Play.ClickCommand.Execute(null);

        Assert.Equal(1, count);
    }
}
