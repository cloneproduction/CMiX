// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Tempo
{
    // The length of a loop: the period of the master beat, or a number of seconds.
    public class Timing : ControlBase
    {
        public Timing(PartFactory parts)
        {
            Timebase = parts.Value<Timebase>().Labeled(nameof(Timebase));
            Seconds = parts.Value<float>().Labeled(nameof(Seconds));
        }

        public GenericValue<Timebase> Timebase { get; set; }
        public GenericValue<float> Seconds { get; set; }

        // The length of one loop in milliseconds. NaN in Beats when there is no beat.
        public double LengthMilliseconds(IAnimatedDouble beat)
        {
            if (Timebase.Value == Tempo.Timebase.Seconds)
                return Seconds.Value * 1000.0;
            if (beat is null)
                return double.NaN;
            return beat.Period;
        }

        // The place in the loop, from 0 to 1: the phase of the beat in Beats, the time since the last Resync wrapped on Seconds in Seconds.
        // NaN when the length is not known or not positive.
        public double LoopPhaseAt(IAnimatedDouble beat, double elapsedMilliseconds)
        {
            var length = LengthMilliseconds(beat);
            if (double.IsNaN(length) || length <= 0)
                return double.NaN;
            if (Timebase.Value == Tempo.Timebase.Beats)
                return beat.Phase;

            var resyncMilliseconds = 0.0;
            if (beat is not null)
                resyncMilliseconds = beat.ResyncMilliseconds;
            // The last tick can come just before the Resync. That time counts as the Resync.
            var sinceResync = Math.Max(0, elapsedMilliseconds - resyncMilliseconds);
            return sinceResync % length / length;
        }

        // The number of whole loops since the last Resync, from the clock of the Studio. 0 when the length is not known or not positive.
        public int LoopsAt(IAnimatedDouble beat, double elapsedMilliseconds)
        {
            var length = LengthMilliseconds(beat);
            if (double.IsNaN(length) || length <= 0)
                return 0;

            var resyncMilliseconds = 0.0;
            if (beat is not null)
                resyncMilliseconds = beat.ResyncMilliseconds;
            var sinceResync = Math.Max(0, elapsedMilliseconds - resyncMilliseconds);
            return (int)Math.Floor(sinceResync / length);
        }
    }
}
