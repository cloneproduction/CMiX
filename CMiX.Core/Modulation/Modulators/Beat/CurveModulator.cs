// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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
            Timebase = parts.Value<CurveTimebase>().Labeled(nameof(Timebase));
            Seconds = parts.Value<float>().Labeled(nameof(Seconds));
            Play = parts.Make<CMiXButton>();
            Play.Click += OnPlayClick;
        }

        private double _playStartMilliseconds = double.NaN;

        private void OnPlayClick(object source, EventArgs args)
        {
            if (AnimatedDouble == null)
                return;
            _playStartMilliseconds = AnimatedDouble.ElapsedMilliseconds;
            _loopStartMilliseconds = AnimatedDouble.ElapsedMilliseconds;
        }

        private double _loopStartMilliseconds;

        protected override void OnResync(object sender, EventArgs e)
        {
            base.OnResync(sender, e);
            if (AnimatedDouble == null)
                return;
            _loopStartMilliseconds = AnimatedDouble.ElapsedMilliseconds;
        }

        // The place of the playhead on the curve, from 0 to 1, at a time of the clock of the Studio.
        // Loop wraps the time since the last Resync or Play on the length. Once runs from the last Play to the end and holds there; before the first Play it is at the end.
        public double PlayheadAt(double elapsedMilliseconds)
        {
            var length = LengthMilliseconds();
            if (double.IsNaN(length) || length <= 0)
                return double.NaN;

            if (Mode.Value == CurvePlayMode.Loop)
                return LoopTime(elapsedMilliseconds) % length / length;

            if (double.IsNaN(_playStartMilliseconds) || elapsedMilliseconds < _playStartMilliseconds)
                return 1;
            return Math.Min(1, (elapsedMilliseconds - _playStartMilliseconds) / length);
        }

        // The clock of the Studio starts again when the master beat changes its periods. A time before the last Resync or Play then counts from 0.
        private double LoopTime(double elapsedMilliseconds)
        {
            if (elapsedMilliseconds < _loopStartMilliseconds)
                return elapsedMilliseconds;
            return elapsedMilliseconds - _loopStartMilliseconds;
        }

        private double LengthMilliseconds()
        {
            if (Timebase.Value == CurveTimebase.Seconds)
                return Seconds.Value * 1000.0;
            if (AnimatedDouble == null)
                return double.NaN;
            return AnimatedDouble.Period;
        }

        public GenericValue<Curve> Curve { get; set; }
        public GenericValue<CurvePlayMode> Mode { get; set; }
        public GenericValue<CurveTimebase> Timebase { get; set; }
        public GenericValue<float> Seconds { get; set; }
        public CMiXButton Play { get; set; }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] { new ModulatorOutput<float>("Value") };
    }
}
