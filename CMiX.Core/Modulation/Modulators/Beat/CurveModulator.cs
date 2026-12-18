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
    public class CurveModulator : BeatTimedModulatorBase, ITimedModulator
    {
        public CurveModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions)
            : base(parts, masterBeat, transactions)
        {
            Curve = parts.Value<Curve>().Labeled(nameof(Curve));
            Mode = parts.Value<CurvePlayMode>().Labeled(nameof(Mode));
            Timing = parts.Make<Timing>();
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
            if (Mode.Value == CurvePlayMode.Loop)
                return Timing.LoopPhaseAt(AnimatedDouble, elapsedMilliseconds);

            var length = Timing.LengthMilliseconds(AnimatedDouble);
            if (double.IsNaN(length) || length <= 0)
                return double.NaN;

            if (double.IsNaN(_playStartMilliseconds))
                return 1;
            return Math.Min(1, TimeSince(_playStartMilliseconds, elapsedMilliseconds) / length);
        }

        // The clock of the Studio never goes back, but a new clock of a new tempo holds 0 until its first tick. A time before the start counts as the start.
        private static double TimeSince(double startMilliseconds, double elapsedMilliseconds) =>
            Math.Max(0, elapsedMilliseconds - startMilliseconds);

        public GenericValue<Curve> Curve { get; set; }
        public GenericValue<CurvePlayMode> Mode { get; set; }
        public Timing Timing { get; set; }
        public CMiXButton Play { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
