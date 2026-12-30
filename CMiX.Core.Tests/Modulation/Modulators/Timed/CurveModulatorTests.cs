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

    private static FakeEnginePlayheads CreateOnceWithTheEngine()
    {
        var engine = new FakeEnginePlayheads(typeof(CurveModulator));
        ((CurveModulator)engine.Modulator).Mode.Value = CurvePlayMode.Once;
        return engine;
    }

    [Fact]
    public async Task PlayheadAt_OnceWithTheEngine_RunsFromThePlaceOfTheEngineToTheEnd()
    {
        await using var engine = CreateOnceWithTheEngine();
        Assert.Equal(1, engine.Playhead);

        foreach (var place in new[] { 0.2, 0.4 })
        {
            engine.Receive(place);
            Assert.Equal(place, engine.Playhead, 6);

            engine.Wait(50);
            Assert.Equal(place + 0.1, engine.Playhead, 6);

            engine.Wait(1000);
            Assert.Equal(1, engine.Playhead);
        }
    }

    [Fact]
    public async Task PlayheadAt_OnceAfterTheEngineStopsInARun_GoesOnToTheEnd()
    {
        await using var engine = CreateOnceWithTheEngine();
        engine.Modulator.Timing.Timebase.Value = Timebase.Seconds;
        engine.Modulator.Timing.Seconds.Value = 2;

        foreach (var place in new[] { 0.2, 0.4 })
        {
            engine.Receive(place);
            Assert.Equal(place, engine.Playhead, 6);

            engine.Wait(600);
            Assert.Equal(place + 0.3, engine.Playhead, 6);

            engine.Wait(2000);
            Assert.Equal(1, engine.Playhead);
        }
    }

    [Fact]
    public async Task Play_WithTheEngine_EndsAtTheNewRun()
    {
        await using var engine = CreateOnceWithTheEngine();

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(1000);
            engine.Receive(0.9999);
            Assert.InRange(engine.Playhead, 0.999, 1);

            ((CurveModulator)engine.Modulator).Play.ClickCommand.Execute(null);
            engine.Wait(16);
            engine.Receive(0.9999);
            Assert.InRange(engine.Playhead, 0.999, 1);

            engine.Wait(16);
            engine.Receive(0.02);
            Assert.Equal(0.02, engine.Playhead, 6);

            engine.Wait(100);
            Assert.Equal(0.22, engine.Playhead, 6);
        }
    }

    [Fact]
    public async Task PlayheadAt_OnceWithAMessageFromBeforeThePlay_RunsFromTheStart()
    {
        await using var engine = CreateOnceWithTheEngine();

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(1000);
            engine.Receive(0.9999);
            Assert.InRange(engine.Playhead, 0.999, 1);
            engine.Wait(10);

            ((CurveModulator)engine.Modulator).Play.ClickCommand.Execute(null);
            Assert.Equal(0, engine.Playhead, 6);

            engine.Wait(100);
            Assert.Equal(0.2, engine.Playhead, 6);
        }
    }

    [Fact]
    public async Task PlayheadAt_OnceThatTheEngineHoldsAtTheEnd_StaysAtTheEnd()
    {
        await using var engine = CreateOnceWithTheEngine();

        for (var frame = 0; frame < 200; frame++)
        {
            engine.Receive(0.9999);
            Assert.InRange(engine.Playhead, 0.999, 1);

            engine.Wait(16);
            Assert.InRange(engine.Playhead, 0.999, 1);
        }
    }

    [Fact]
    public async Task PlayheadAt_OnceInPause_AddsNoAge()
    {
        await using var engine = CreateOnceWithTheEngine();
        engine.Modulator.MasterBeat.Pause.Value = true;

        foreach (var place in new[] { 0.2, 0.4 })
        {
            engine.Receive(place);
            Assert.Equal(place, engine.Playhead, 6);

            engine.WaitInPause(100);
            Assert.Equal(place, engine.Playhead, 6);
        }

        engine.Modulator.MasterBeat.Pause.Value = false;
        Assert.Equal(0.6, engine.Playhead, 6);
    }

    [Fact]
    public async Task PlayheadAt_OnceAfterAResync_GoesOn()
    {
        await using var engine = CreateOnceWithTheEngine();
        engine.Wait(100);
        engine.Receive(0.2);

        for (var round = 1; round <= 2; round++)
        {
            engine.Wait(50);
            engine.Resync();
            Assert.Equal(0.2 + round * 0.1, engine.Playhead, 6);
        }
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
