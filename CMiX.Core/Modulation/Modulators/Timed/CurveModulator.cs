// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Curves;
using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Modulation.Modulators;

// Plays a curve over a length in beats of the master beat or in seconds. Loop plays it again and again. Once plays it one time after Play.
public class CurveModulator : TimedModulatorBase
{
    public CurveModulator(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorPlayheadReader playheads)
        : base(parts, masterBeat, transactions, playheads)
    {
        Curve = parts.Value<Curve>().Labeled(nameof(Curve));
        Mode = parts.Value<CurvePlayMode>().Labeled(nameof(Mode));
        Play = parts.Make<CMiXButton>();
        Play.Click += OnPlayClick;
    }

    // The time of the last Play, and the start of the run. A playhead of the engine moves only the start.
    private double _playedAtMilliseconds = double.NegativeInfinity;
    private double _playStartMilliseconds = double.NaN;
    private bool _playWaitsForClock;

    // A Play before the clock is set starts at the first time of that clock.
    private void OnPlayClick(object source, EventArgs args)
    {
        if (AnimatedDouble is null)
        {
            _playWaitsForClock = true;
            return;
        }
        StartRun();
    }

    private void StartRun()
    {
        _playedAtMilliseconds = AnimatedDouble.ElapsedMilliseconds;
        _playStartMilliseconds = _playedAtMilliseconds;
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName != nameof(AnimatedDouble) || AnimatedDouble is null || !_playWaitsForClock)
            return;
        _playWaitsForClock = false;
        StartRun();
    }

    // The place of the playhead on the curve, from 0 to 1, at a time of the clock of the Studio.
    // Loop in Beats is the phase of the beat. Loop in Seconds wraps the time since the start on the length.
    // Once runs from the place of the engine, else from the last start, to the end and holds there.
    // Before the first Play and with no engine it is at the end. A Resync does not change it.
    public override double PlayheadAt(double elapsedMilliseconds)
    {
        if (Mode.Value == CurvePlayMode.Loop)
            return Timing.LoopPhaseAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds));

        var length = Timing.LengthMilliseconds(AnimatedDouble);
        if (double.IsNaN(length) || length <= 0)
            return double.NaN;

        if (EnginePlayheadSince(_playedAtMilliseconds, elapsedMilliseconds) is { } playhead)
            _playStartMilliseconds = elapsedMilliseconds - playhead.AgeMilliseconds - playhead.Phase * length;

        if (double.IsNaN(_playStartMilliseconds))
            return 1;
        return Math.Min(1, TimeSince(_playStartMilliseconds, elapsedMilliseconds) / length);
    }

    // The clock of the Studio never goes back, but a beat that nothing observes keeps the time of its last tick. A time before the start counts as the start.
    private static double TimeSince(double startMilliseconds, double elapsedMilliseconds) =>
        Math.Max(0, elapsedMilliseconds - startMilliseconds);

    public GenericValue<Curve> Curve { get; set; }
    public GenericValue<CurvePlayMode> Mode { get; set; }
    public CMiXButton Play { get; set; }

    public override IReadOnlyList<IModulatorOutput> Outputs { get; } = [new ModulatorOutput<float>("Value")];
}
