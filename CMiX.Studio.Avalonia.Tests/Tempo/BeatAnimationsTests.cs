using System.ComponentModel;
using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tempo;

// The beat clock runs only while something observes a position.
public class BeatAnimationsTests
{
    private readonly FakeTimeProvider time = new();

    [AvaloniaFact]
    public void Clock_StaysIdle_WhileNothingObservesAPosition()
    {
        var animations = NewBeatAnimations();

        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        Assert.False(animations.IsRunning);
        foreach (var animatedDouble in animations.AnimatedDoubles)
            Assert.False(animatedDouble.IsObserved);
    }

    [AvaloniaFact]
    public void Clock_Starts_WhenABindingObservesAPosition()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        PropertyChangedEventHandler handler = (s, e) => { };
        animations.AnimatedDoubles[1].PropertyChanged += handler;

        Assert.True(animations.IsRunning);
        Assert.True(animations.AnimatedDoubles[1].IsObserved);
        Assert.False(animations.AnimatedDoubles[0].IsObserved);

        animations.AnimatedDoubles[1].PropertyChanged -= handler;

        Assert.False(animations.AnimatedDoubles[1].IsObserved);
    }

    [AvaloniaFact]
    public void Tick_AfterTheLastObserverLeft_StopsTheClock()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);
        PropertyChangedEventHandler handler = (_, _) => { };

        for (var i = 0; i < 2; i++)
        {
            animations.AnimatedDoubles[1].PropertyChanged += handler;
            Assert.True(animations.IsRunning);

            animations.AnimatedDoubles[1].PropertyChanged -= handler;
            animations.Tick();

            Assert.False(animations.IsRunning);
        }
    }

    [AvaloniaFact]
    public void Clock_Starts_WhenARandomModulatorListensForPulses()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        EventHandler handler = (s, e) => { };
        animations.AnimatedDoubles[0].PositionChanged += handler;

        Assert.True(animations.IsRunning);
        Assert.True(animations.AnimatedDoubles[0].IsObserved);
    }

    // Multiply and Divide move only the index in the table, so the instances and their observers stay.
    [AvaloniaFact]
    public void MakeStoryBoard_OnAnUnchangedPeriodTable_KeepsTheInstancesAndTheirObservers()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        var built = animations.AnimatedDoubles.ToList();
        EventHandler handler = (s, e) => { };
        animations.AnimatedDoubles[1].PositionChanged += handler;

        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        Assert.Equal(built.Count, animations.AnimatedDoubles.Count);
        for (var i = 0; i < built.Count; i++)
            Assert.Same(built[i], animations.AnimatedDoubles[i]);

        Assert.True(animations.AnimatedDoubles[1].IsObserved);
        Assert.True(animations.IsRunning);
    }

    // A table that really changed, which is what a tap and a BPM entry produce, still rebuilds.
    [AvaloniaFact]
    public void MakeStoryBoard_OnAChangedPeriodTable_StillRebuilds()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);

        var built = animations.AnimatedDoubles.ToList();

        animations.MakeStoryBoard([250f, 500f, 1000f]);

        Assert.Equal(3, animations.AnimatedDoubles.Count);
        for (var i = 0; i < built.Count; i++)
            Assert.NotSame(built[i], animations.AnimatedDoubles[i]);
        Assert.Equal(250d, animations.AnimatedDoubles[0].Period);
    }

    // After a multiply and a divide of the tempo, the step modulator keeps the same animated double as before.
    [AvaloniaFact]
    public void StepModulator_KeepsTheSameAnimatedDouble_AcrossTempoClicks()
    {
        var provider = NewProvider();
        var masterBeat = provider.GetRequiredService<MasterBeat>();

        // Attached before the modulator is resolved, as App does at startup, so the
        // modulator has a provider to resolve its animated double from.
        provider.GetRequiredService<BeatAnimations>().Attach();
        var modulator = provider.GetRequiredService<StepModulator>();

        var animatedDouble = modulator.AnimatedDouble;
        Assert.NotNull(animatedDouble);

        masterBeat.Multiply();
        masterBeat.Divide();

        Assert.Same(animatedDouble, modulator.AnimatedDouble);
    }

    // A timed modulator does not keep the clock of its beat running when no view shows it.
    [AvaloniaTheory]
    [InlineData(typeof(RandomModulator))]
    [InlineData(typeof(StepModulator))]
    public void TimedModulator_WithNoView_DoesNotObserveItsAnimatedDouble(Type type)
    {
        var provider = NewProvider();
        provider.GetRequiredService<BeatAnimations>().Attach();
        var modulator = (TimedModulatorBase)provider.GetRequiredService(type);

        var animatedDouble = (AnimatedDouble)modulator.AnimatedDouble;

        Assert.NotNull(animatedDouble);
        Assert.False(animatedDouble.IsObserved);
    }

    [AvaloniaFact]
    public void Attach_OnAPeriodChangeOfTheMasterBeat_MakesANewStoryboard()
    {
        var provider = NewProvider();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var animations = provider.GetRequiredService<BeatAnimations>();
        animations.Attach();
        var built = animations.AnimatedDoubles.ToList();

        masterBeat.BPM = masterBeat.BPM / 2;

        Assert.Equal(masterBeat.Periods.Length, animations.AnimatedDoubles.Count);
        for (var i = 0; i < built.Count; i++)
        {
            Assert.NotSame(built[i], animations.AnimatedDoubles[i]);
            Assert.Equal(masterBeat.Periods[i], animations.AnimatedDoubles[i].Period);
        }
        Assert.Contains(masterBeat.AnimatedDouble, animations.AnimatedDoubles.Cast<IAnimatedDouble>());
    }

    [AvaloniaFact]
    public void Resync_OfTheMasterBeat_StartsThePhaseAgainFromZero()
    {
        var provider = NewProvider();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var animations = provider.GetRequiredService<BeatAnimations>();
        animations.Attach();
        var beat = (AnimatedDouble)masterBeat.AnimatedDouble;
        PropertyChangedEventHandler handler = (s, e) => { };
        beat.PropertyChanged += handler;
        Advance(100);
        animations.Tick();
        var before = beat.Phase;

        masterBeat.Resync.ClickCommand.Execute(null);
        animations.Tick();

        Assert.Equal(0.1, before, 9);
        Assert.Equal(0, beat.Phase);
        Assert.Equal(0, beat.Loops);
        beat.PropertyChanged -= handler;
    }

    [AvaloniaFact]
    public void Resync_OfTheMasterBeat_GivesTheTimeOfTheResyncToEveryBeatAndToANewTempo()
    {
        var provider = NewProvider();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var animations = provider.GetRequiredService<BeatAnimations>();
        animations.Attach();
        Advance(20);

        masterBeat.Resync.ClickCommand.Execute(null);
        var resync = animations.AnimatedDoubles[0].ResyncMilliseconds;
        masterBeat.BPM = masterBeat.BPM / 2;

        Assert.True(resync > 0);
        foreach (var animatedDouble in animations.AnimatedDoubles)
            Assert.Equal(resync, animatedDouble.ResyncMilliseconds);
    }

    [Fact]
    public void Phase_OneTick_IsTheFractionOfThePeriod()
    {
        var animatedDouble = new AnimatedDouble(1000);

        animatedDouble.Tick(2250, 2.25);

        Assert.Equal(0.25, animatedDouble.Phase, 9);
        Assert.Equal(0.75 * 0.75, animatedDouble.AnimationPosition, 9);
        Assert.Equal(2, animatedDouble.Loops);
    }

    [Fact]
    public void Tick_LoopsThatDoNotStartWithTheClock_KeepsTheClockTimeAndThePlaceOfTheLoops()
    {
        var animatedDouble = new AnimatedDouble(1000);

        animatedDouble.Tick(10250, 3.25);

        Assert.Equal(10250, animatedDouble.ElapsedMilliseconds);
        Assert.Equal(3, animatedDouble.Loops);
        Assert.Equal(0.25, animatedDouble.Phase, 9);
    }

    [Fact]
    public void Tick_AReaderOfTheTime_ReadsThePhaseOfTheSameTick()
    {
        var animatedDouble = new AnimatedDouble(1000);
        var phaseAtTheTime = double.NaN;
        ((System.ComponentModel.INotifyPropertyChanged)animatedDouble).PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AnimatedDouble.ElapsedMilliseconds))
                phaseAtTheTime = animatedDouble.Phase;
        };

        animatedDouble.Tick(250, 0.25);

        Assert.Equal(0.25, phaseAtTheTime, 9);
    }

    [Fact]
    public void Tick_AReaderOfThePulse_ReadsTheLoopsAndThePhaseOfTheSameTick()
    {
        var animatedDouble = new AnimatedDouble(1000);
        var place = double.NaN;
        animatedDouble.PositionChanged += (_, _) => place = animatedDouble.Loops + animatedDouble.Phase;

        animatedDouble.Tick(3250, 3.25);
        Assert.Equal(3.25, place, 9);

        animatedDouble.Tick(4500, 4.5);
        Assert.Equal(4.5, place, 9);
    }

    [AvaloniaFact]
    public void MakeStoryBoard_OnAChangedPeriodTable_KeepsTheClockGoingForward()
    {
        var animations = NewBeatAnimations();
        animations.MakeStoryBoard([500f, 1000f, 2000f]);
        Advance(20);
        var before = animations.ClockMilliseconds;

        animations.MakeStoryBoard([250f, 500f, 1000f]);

        Assert.True(animations.ClockMilliseconds >= before);
    }

    [Fact]
    public void Phase_OverOnePeriod_RisesFromZeroToOne()
    {
        var animatedDouble = new AnimatedDouble(1000);
        var phases = new List<double>();

        for (var elapsedMs = 0; elapsedMs < 1000; elapsedMs += 100)
        {
            animatedDouble.Tick(elapsedMs, elapsedMs / 1000.0);
            phases.Add(animatedDouble.Phase);
        }

        Assert.Equal(0, phases[0], 9);
        for (var i = 1; i < phases.Count; i++)
            Assert.Equal(0.1, phases[i] - phases[i - 1], 9);
        Assert.True(phases[^1] < 1);

        animatedDouble.Tick(1000, 1);

        Assert.Equal(0, animatedDouble.Phase, 9);
    }

    [AvaloniaFact]
    public void Pause_OnAndOffTwice_HoldsTheClockAndLetsItGoOn()
    {
        var animations = NewAttached(out var masterBeat);

        for (var i = 0; i < 2; i++)
        {
            masterBeat.Pause.Value = true;
            AssertClockHolds(animations);

            masterBeat.Pause.Value = false;
            AssertClockRuns(animations);
        }
    }

    [AvaloniaFact]
    public void Tick_InPause_KeepsThePulseAndTheTimeOfAnObservedBeat()
    {
        var animations = NewAttached(out var masterBeat);
        var beat = (AnimatedDouble)masterBeat.AnimatedDouble;
        var changes = 0;
        PropertyChangedEventHandler handler = (_, _) => changes++;
        beat.PropertyChanged += handler;
        Advance(20);
        masterBeat.Pause.Value = true;
        animations.Tick();
        var position = beat.AnimationPosition;
        var elapsed = beat.ElapsedMilliseconds;
        changes = 0;

        Advance(20);
        animations.Tick();

        Assert.True(elapsed > 0);
        Assert.Equal(position, beat.AnimationPosition);
        Assert.Equal(elapsed, beat.ElapsedMilliseconds);
        Assert.Equal(0, changes);
        beat.PropertyChanged -= handler;
    }

    [AvaloniaFact]
    public void BPM_ChangedInPause_MakesANewStoryboardAndKeepsTheClockOnHold()
    {
        var animations = NewAttached(out var masterBeat);
        masterBeat.Pause.Value = true;
        var held = animations.ClockMilliseconds;
        var built = animations.AnimatedDoubles[0];

        masterBeat.BPM = masterBeat.BPM / 2;

        Assert.NotSame(built, animations.AnimatedDoubles[0]);
        AssertClockHolds(animations);
        Assert.Equal(held, animations.ClockMilliseconds);
    }

    [AvaloniaFact]
    public void Resync_InPause_StartsThePhaseFromZeroAtThePlay()
    {
        var animations = NewAttached(out var masterBeat);
        var beat = (AnimatedDouble)masterBeat.AnimatedDouble;
        PropertyChangedEventHandler handler = (_, _) => { };
        beat.PropertyChanged += handler;
        Advance(20);
        masterBeat.Pause.Value = true;
        animations.Tick();
        Assert.True(beat.Phase > 0);

        masterBeat.Resync.ClickCommand.Execute(null);
        Advance(20);
        animations.Tick();
        Assert.Equal(0, beat.Phase);

        var held = animations.ClockMilliseconds;
        masterBeat.Pause.Value = false;
        Advance(20);
        animations.Tick();

        Assert.True(beat.Phase > 0);
        Assert.Equal((beat.ElapsedMilliseconds - held) % beat.Period / beat.Period, beat.Phase, 9);
        beat.PropertyChanged -= handler;
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void FromModel_WithPauseOn_HoldsTheClock(bool isLoadedBeforeAttach)
    {
        var provider = NewProvider();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var animations = provider.GetRequiredService<BeatAnimations>();
        var model = new MasterBeatModel { Pause = new GenericValueModel<bool>(true) };

        if (isLoadedBeforeAttach)
            masterBeat.FromModel(model);
        animations.Attach();
        if (!isLoadedBeforeAttach)
            masterBeat.FromModel(model);

        AssertClockHolds(animations);

        masterBeat.FromModel(new MasterBeatModel());
        AssertClockRuns(animations);
    }

    [AvaloniaFact]
    public void Loops_AfterThreeBeats_IsThree()
    {
        var animations = NewAttached(out var masterBeat);
        Advance(3250);

        AssertPlace(3.25, animations, masterBeat.AnimatedDouble);
        AssertPlace(3.25 * 4, animations, masterBeat.AnimatedDoubleProvider(MasterBeatModel.CenterIndex - 2));
        AssertPlace(3.25 / 4, animations, masterBeat.AnimatedDoubleProvider(MasterBeatModel.CenterIndex + 2));
    }

    [AvaloniaFact]
    public void BPM_ChangedTwice_KeepsThePlaceInTheBeat()
    {
        var animations = NewAttached(out var masterBeat);
        Advance(10250);
        AssertPlace(10.25, animations, masterBeat.AnimatedDouble);

        masterBeat.BPM = 120;
        AssertPlaceBeforeATick(10.25, masterBeat.AnimatedDouble);
        AssertPlace(10.25, animations, masterBeat.AnimatedDouble);
        Advance(250);
        AssertPlace(10.75, animations, masterBeat.AnimatedDouble);

        masterBeat.BPM = 30;
        AssertPlaceBeforeATick(10.75, masterBeat.AnimatedDouble);
        AssertPlace(10.75, animations, masterBeat.AnimatedDouble);
        Advance(1000);
        AssertPlace(11.25, animations, masterBeat.AnimatedDouble);
    }

    [AvaloniaFact]
    public void BPM_ChangedWhileNoBeatIsObserved_KeepsThePlaceInTheBeat()
    {
        NewAttached(out var masterBeat);
        Advance(2250);

        masterBeat.BPM = 120;
        AssertPlaceBeforeATick(2.25, masterBeat.AnimatedDouble);
        Advance(5250);

        masterBeat.BPM = 60;
        AssertPlaceBeforeATick(12.75, masterBeat.AnimatedDouble);
    }

    [AvaloniaFact]
    public void Multiply_ThenDivide_KeepsThePlaceInTheBeat()
    {
        var animations = NewAttached(out var masterBeat);
        Advance(1250);

        for (var beats = 1.25; beats < 5; beats += 2)
        {
            masterBeat.Multiply();
            AssertPlace(beats, animations, masterBeat.AnimatedDouble);
            Advance(500);
            AssertPlace(beats + 1, animations, masterBeat.AnimatedDouble);

            masterBeat.Divide();
            AssertPlace(beats + 1, animations, masterBeat.AnimatedDouble);
            Advance(1000);
        }
    }

    [AvaloniaTheory]
    [InlineData(0f)]
    [InlineData(-500f)]
    [InlineData(float.NaN)]
    public void Period_OfZeroThenGood_HoldsThenGoesOn(float period)
    {
        var animations = NewAttached(out var masterBeat);
        Advance(1250);

        for (var beats = 1.25; beats < 4; beats++)
        {
            masterBeat.Period.Value = period;
            Advance(700);
            AssertPlace(beats, animations, masterBeat.AnimatedDouble);

            masterBeat.Period.Value = 1000;
            AssertPlace(beats, animations, masterBeat.AnimatedDouble);
            Advance(1000);
        }
    }

    // A model with no table makes the table from the period, so every period of it is zero.
    [AvaloniaFact]
    public void FromModel_WithAPeriodOfZeroThenGood_HoldsThenGoesOn()
    {
        var animations = NewAttached(out var masterBeat);
        Advance(1250);

        for (var beats = 1.25; beats < 4; beats++)
        {
            masterBeat.FromModel(new MasterBeatModel { Period = new GenericValueModel<float>(0), Periods = null! });
            Advance(700);
            AssertPlace(beats, animations, masterBeat.AnimatedDouble);

            masterBeat.FromModel(new MasterBeatModel());
            AssertPlace(beats, animations, masterBeat.AnimatedDouble);
            Advance(1000);
        }
    }

    private void Advance(double milliseconds) => time.Now += (long)(milliseconds * time.TimestampFrequency / 1000);

    // Ticks while the beat is observed, then compares its whole loops and its phase.
    private static void AssertPlace(double loops, BeatAnimations animations, IAnimatedDouble beat)
    {
        EventHandler handler = (_, _) => { };
        beat.PositionChanged += handler;
        animations.Tick();
        beat.PositionChanged -= handler;

        AssertPlaceBeforeATick(loops, beat);
    }

    private static void AssertPlaceBeforeATick(double loops, IAnimatedDouble beat)
    {
        Assert.Equal((int)loops, beat.Loops);
        Assert.Equal(loops - (int)loops, beat.Phase, 9);
    }

    private void AssertClockHolds(BeatAnimations animations)
    {
        var before = animations.ClockMilliseconds;
        Advance(20);
        Assert.Equal(before, animations.ClockMilliseconds);
    }

    private void AssertClockRuns(BeatAnimations animations)
    {
        var before = animations.ClockMilliseconds;
        Advance(20);
        Assert.True(animations.ClockMilliseconds > before);
    }

    private IServiceProvider NewProvider() =>
        TestServiceProviderFactory.Create(services => services.AddSingleton<TimeProvider>(time));

    private BeatAnimations NewAttached(out MasterBeat masterBeat)
    {
        var provider = NewProvider();
        var animations = provider.GetRequiredService<BeatAnimations>();
        animations.Attach();
        masterBeat = provider.GetRequiredService<MasterBeat>();
        return animations;
    }

    private BeatAnimations NewBeatAnimations() =>
        NewProvider().GetRequiredService<BeatAnimations>();
}
