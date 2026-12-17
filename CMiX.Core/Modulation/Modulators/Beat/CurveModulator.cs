// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;

namespace CMiX.Core.Modulation.Modulators
{
    // Plays a curve over a length in beats of the master beat or in seconds. Loop plays it again and again. Once plays it one time after Play.
    public class CurveModulator : BeatTimedModulatorBase
    {
        public CurveModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Curve = parts.Value<Curve>().Labeled(nameof(Curve));
            Mode = parts.Value<CurvePlayMode>().Labeled(nameof(Mode));
            Timebase = parts.Value<Timebase>().Labeled(nameof(Timebase));
            Seconds = parts.Value<float>().Labeled(nameof(Seconds));
            Play = parts.Make<CMiXButton>();
            Play.Click += OnPlayClick;
        }

        private double _playStartMilliseconds = double.NaN;
        private bool _playWaitsForClock;

        // A Play before the clock is set starts at the first time of that clock.
        private void OnPlayClick(object source, EventArgs args)
        {
            if (AnimatedDouble == null)
            {
                _playWaitsForClock = true;
                return;
            }
            _playStartMilliseconds = AnimatedDouble.ElapsedMilliseconds;
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.PropertyName != nameof(AnimatedDouble) || AnimatedDouble == null || !_playWaitsForClock)
                return;
            _playWaitsForClock = false;
            _playStartMilliseconds = AnimatedDouble.ElapsedMilliseconds;
        }

        // The place of the playhead on the curve, from 0 to 1, at a time of the clock of the Studio.
        // Loop in Beats is the phase of the beat. Loop in Seconds wraps the clock on the length.
        // Once runs from the last Play to the end and holds there; before the first Play it is at the end.
        public double PlayheadAt(double elapsedMilliseconds)
        {
            var length = LengthMilliseconds();
            if (double.IsNaN(length) || length <= 0)
                return double.NaN;

            if (Mode.Value == CurvePlayMode.Loop && Timebase.Value == Modulators.Timebase.Beats)
                return AnimatedDouble.Phase;
            if (Mode.Value == CurvePlayMode.Loop)
                return elapsedMilliseconds % length / length;

            if (double.IsNaN(_playStartMilliseconds))
                return 1;
            return Math.Min(1, TimeSince(_playStartMilliseconds, elapsedMilliseconds) / length);
        }

        // The clock of the Studio never goes back, but a new clock of a new tempo holds 0 until its first tick. A time before the start counts as the start.
        private static double TimeSince(double startMilliseconds, double elapsedMilliseconds) =>
            Math.Max(0, elapsedMilliseconds - startMilliseconds);

        private double LengthMilliseconds()
        {
            if (Timebase.Value == Modulators.Timebase.Seconds)
                return Seconds.Value * 1000.0;
            if (AnimatedDouble == null)
                return double.NaN;
            return AnimatedDouble.Period;
        }

        public GenericValue<Curve> Curve { get; set; }
        public GenericValue<CurvePlayMode> Mode { get; set; }
        public GenericValue<Timebase> Timebase { get; set; }
        public GenericValue<float> Seconds { get; set; }
        public CMiXButton Play { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
