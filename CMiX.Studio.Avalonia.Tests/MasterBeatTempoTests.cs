// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Studio.Avalonia.Animations;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class MasterBeatTempoTests
    {
        private readonly AnimatedDouble pulse = new(500);
        private readonly MasterBeatTempo tempo;

        public MasterBeatTempoTests()
        {
            var masterBeat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();
            masterBeat.AnimatedDouble = pulse;
            tempo = new MasterBeatTempo(masterBeat);
        }

        // Moves the pulse to a part of the beat, from 0 (the start) to 1.
        private void MoveTo(double done) => pulse.AnimationPosition = (1 - done) * (1 - done);

        private void NextBeat()
        {
            MoveTo(0.9);
            MoveTo(0);
        }

        [Fact]
        public void Pulse_FourBeats_CountsThemAndFlashesOnTheFirst()
        {
            tempo.ResyncCommand.Execute(null);
            MoveTo(0);

            foreach (var expected in new[] { 1, 2, 3 })
            {
                NextBeat();
                Assert.Equal(expected, tempo.CurrentBeat);
                Assert.Equal(0, tempo.BarFlash);
            }

            NextBeat();
            Assert.Equal(0, tempo.CurrentBeat);
            Assert.Equal(1, tempo.BarFlash, 0.001);

            MoveTo(0.5);
            Assert.Equal(0, tempo.BarFlash, 0.001);
        }

        [Fact]
        public void Pause_ANewBeat_KeepsTheBeatAndHidesTheFlash()
        {
            tempo.ResyncCommand.Execute(null);

            tempo.Pause = true;
            NextBeat();

            Assert.Equal(0, tempo.CurrentBeat);
            Assert.Equal(0, tempo.BarFlash);
        }

        [Fact]
        public void Resync_JustBeforeAPulse_StaysOnBeatOneAtThatPulse()
        {
            MoveTo(0);
            MoveTo(0.9);

            tempo.ResyncCommand.Execute(null);
            Assert.Equal(1, tempo.BarFlash);
            MoveTo(0);

            Assert.Equal(0, tempo.CurrentBeat);
            Assert.True(tempo.BarFlash > 0);
            NextBeat();
            Assert.Equal(1, tempo.CurrentBeat);
        }

        [Fact]
        public void Resync_JustAfterAPulse_GoesToBeatTwoAtTheNextPulse()
        {
            MoveTo(0);
            MoveTo(0.1);

            tempo.ResyncCommand.Execute(null);
            NextBeat();

            Assert.Equal(1, tempo.CurrentBeat);
        }
    }
}
