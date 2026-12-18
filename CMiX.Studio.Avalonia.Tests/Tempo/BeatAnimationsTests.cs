using System.ComponentModel;
using Avalonia.Headless.XUnit;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Studio.Avalonia.Tempo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Tempo
{
    // The beat clock runs only while something observes a position.
    public class BeatAnimationsTests
    {
        [AvaloniaFact]
        public void Clock_StaysIdle_WhileNothingObservesAPosition()
        {
            var animations = NewBeatAnimations();

            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

            Assert.False(animations.IsRunning);
            foreach (var animatedDouble in animations.AnimatedDoubles)
                Assert.False(animatedDouble.IsObserved);
        }

        [AvaloniaFact]
        public void Clock_Starts_WhenABindingObservesAPosition()
        {
            var animations = NewBeatAnimations();
            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

            PropertyChangedEventHandler handler = (s, e) => { };
            animations.AnimatedDoubles[1].PropertyChanged += handler;

            Assert.True(animations.IsRunning);
            Assert.True(animations.AnimatedDoubles[1].IsObserved);
            Assert.False(animations.AnimatedDoubles[0].IsObserved);

            animations.AnimatedDoubles[1].PropertyChanged -= handler;

            Assert.False(animations.AnimatedDoubles[1].IsObserved);
        }

        [AvaloniaFact]
        public void Clock_Starts_WhenARandomModulatorListensForPulses()
        {
            var animations = NewBeatAnimations();
            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

            EventHandler handler = (s, e) => { };
            animations.AnimatedDoubles[0].PositionChanged += handler;

            Assert.True(animations.IsRunning);
            Assert.True(animations.AnimatedDoubles[0].IsObserved);
        }

        // Multiply and divide only move the index into the period table, so the table they announce
        // is the one already built. Rebuilding it anyway replaced all fifteen instances, which took
        // every observer with it and restarted the stopwatch the positions are a closed form of.
        [AvaloniaFact]
        public void MakeStoryBoard_OnAnUnchangedPeriodTable_KeepsTheInstancesAndTheirObservers()
        {
            var animations = NewBeatAnimations();
            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

            var built = animations.AnimatedDoubles.ToList();
            EventHandler handler = (s, e) => { };
            animations.AnimatedDoubles[1].PositionChanged += handler;

            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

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
            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });

            var built = animations.AnimatedDoubles.ToList();

            animations.MakeStoryBoard(new[] { 250f, 500f, 1000f });

            Assert.Equal(3, animations.AnimatedDoubles.Count);
            for (var i = 0; i < built.Count; i++)
                Assert.NotSame(built[i], animations.AnimatedDoubles[i]);
            Assert.Equal(250d, animations.AnimatedDoubles[0].Period);
        }

        // After a multiply and a divide of the tempo, the beat step modulator steps the same animated double as before.
        [AvaloniaFact]
        public void BeatStepModulator_KeepsSteppingTheSameStoryboard_AcrossTempoClicks()
        {
            var provider = TestServiceProviderFactory.Create();
            var masterBeat = provider.GetRequiredService<MasterBeat>();

            // Attached before the modifier is resolved, exactly as App does at startup, so the
            // modifier has a provider to resolve its animated double from.
            provider.GetRequiredService<BeatAnimations>().Attach();
            var modifier = provider.GetRequiredService<BeatStepModulator>();

            var stepped = modifier.AnimatedDouble;
            Assert.NotNull(stepped);

            masterBeat.Multiply();
            masterBeat.Divide();

            Assert.Same(stepped, modifier.AnimatedDouble);
            Assert.True(((AnimatedDouble)modifier.AnimatedDouble).IsObserved);

            var before = modifier.BeatSteps.CurrentStepIndex;
            Pulse((AnimatedDouble)modifier.AnimatedDouble);

            Assert.Equal(before + 1, modifier.BeatSteps.CurrentStepIndex);
        }

        // A Random has no steps, so it does not keep the clock of its beat running when no view shows it.
        [AvaloniaFact]
        public void RandomModulator_WithNoView_DoesNotObserveItsAnimatedDouble()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<BeatAnimations>().Attach();
            var modulator = provider.GetRequiredService<RandomModulator>();

            var animatedDouble = (AnimatedDouble)modulator.AnimatedDouble;

            Assert.NotNull(animatedDouble);
            Assert.False(animatedDouble.IsObserved);
        }

        // A tick of the clock does not make the beat modifier subscribe to its animated double again.
        [AvaloniaFact]
        public void BeatStepModulator_DoesNotResubscribeItsAnimatedDouble_OnEveryPerTickPositionChange()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<BeatAnimations>().Attach();
            var modifier = provider.GetRequiredService<BeatStepModulator>();

            var animatedDouble = (AnimatedDouble)modifier.AnimatedDouble;
            Assert.NotNull(animatedDouble);
            Assert.True(animatedDouble.IsObserved);

            var observationStartedCount = 0;
            animatedDouble.ObservationStarted += (s, e) => observationStartedCount++;

            for (int i = 0; i < 20; i++)
                animatedDouble.AnimationPosition = i % 2 == 0 ? 0.2 : 0.8;

            Assert.Same(animatedDouble, modifier.AnimatedDouble);
            Assert.True(animatedDouble.IsObserved);
            // A resubscribe drops the count to zero and back to one, which fires ObservationStarted
            // again. Zero further firings after the initial subscribe means the count never dipped.
            Assert.Equal(0, observationStartedCount);
        }

        [AvaloniaFact]
        public void Attach_OnAPeriodChangeOfTheMasterBeat_MakesANewStoryboard()
        {
            var provider = TestServiceProviderFactory.Create();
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
            var provider = TestServiceProviderFactory.Create();
            var masterBeat = provider.GetRequiredService<MasterBeat>();
            var animations = provider.GetRequiredService<BeatAnimations>();
            animations.Attach();
            var beat = (AnimatedDouble)masterBeat.AnimatedDouble;
            PropertyChangedEventHandler handler = (s, e) => { };
            beat.PropertyChanged += handler;
            System.Threading.Thread.Sleep(100);
            animations.Tick();
            var before = beat.Phase;

            masterBeat.Resync.ClickCommand.Execute(null);
            animations.Tick();

            Assert.True(beat.Phase < before);
            Assert.True(beat.Phase < 0.05);
            beat.PropertyChanged -= handler;
        }

        [AvaloniaFact]
        public void Resync_OfTheMasterBeat_GivesTheTimeOfTheResyncToEveryBeatAndToANewTempo()
        {
            var provider = TestServiceProviderFactory.Create();
            var masterBeat = provider.GetRequiredService<MasterBeat>();
            var animations = provider.GetRequiredService<BeatAnimations>();
            animations.Attach();
            System.Threading.Thread.Sleep(20);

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

            animatedDouble.Tick(2250, 0);

            Assert.Equal(0.25, animatedDouble.Phase, 9);
            Assert.Equal(0.75 * 0.75, animatedDouble.AnimationPosition, 9);
        }

        [Fact]
        public void Tick_AfterAStoryBoardStart_KeepsTheClockTimeAndCountsThePhaseFromTheStart()
        {
            var animatedDouble = new AnimatedDouble(1000);

            animatedDouble.Tick(10250, 10000);

            Assert.Equal(10250, animatedDouble.ElapsedMilliseconds);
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

            animatedDouble.Tick(250, 0);

            Assert.Equal(0.25, phaseAtTheTime, 9);
        }

        [AvaloniaFact]
        public void MakeStoryBoard_OnAChangedPeriodTable_KeepsTheClockGoingForward()
        {
            var animations = NewBeatAnimations();
            animations.MakeStoryBoard(new[] { 500f, 1000f, 2000f });
            System.Threading.Thread.Sleep(20);
            var before = animations.ClockMilliseconds;

            animations.MakeStoryBoard(new[] { 250f, 500f, 1000f });

            Assert.True(animations.ClockMilliseconds >= before);
        }

        [Fact]
        public void Phase_OverOnePeriod_RisesFromZeroToOne()
        {
            var animatedDouble = new AnimatedDouble(1000);
            var phases = new List<double>();

            for (var elapsedMs = 0; elapsedMs < 1000; elapsedMs += 100)
            {
                animatedDouble.Tick(elapsedMs, 0);
                phases.Add(animatedDouble.Phase);
            }

            Assert.Equal(0, phases[0], 9);
            for (var i = 1; i < phases.Count; i++)
                Assert.Equal(0.1, phases[i] - phases[i - 1], 9);
            Assert.True(phases[^1] < 1);

            animatedDouble.Tick(1000, 0);

            Assert.Equal(0, animatedDouble.Phase, 9);
        }

        private static BeatAnimations NewBeatAnimations() =>
            TestServiceProviderFactory.Create().GetRequiredService<BeatAnimations>();

        // One beat seen by a modifier: the position falls below the halfway mark and rises back
        // through it, which is where RandomModulator advances its step.
        private static void Pulse(AnimatedDouble animatedDouble)
        {
            animatedDouble.AnimationPosition = 0.2;
            animatedDouble.AnimationPosition = 0.8;
        }
    }
}
