// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Modulation.Modulators;

// A modulator that plays over a Timing, with a beat index, a center and a width.
public abstract partial class TimedModulatorBase : ModulatorBase, IDisposable, IBeatModulator, ITimedModulator
{
    protected TimedModulatorBase(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorPlayheadReader playheads)
    {
        Timing = parts.Make<Timing>();
        BeatIndex = parts.Value<int>();
        Center = parts.Value<float>();
        Width = parts.Value<float>();

        _transactions = transactions;
        _playheads = playheads;

        _onBPMChanged = (s, e) =>
        {
            if (e.PropertyName != nameof(GenericValue<int>.Value) && e.PropertyName != nameof(MasterBeat.Periods))
                return;

            OnPropertyChanged(nameof(BPM));
            UpdateAnimatedDouble();
        };
        BeatIndex.PropertyChanged += _onBPMChanged;
        BeatIndex.PropertyChanged += OnBeatIndexChanged;

        MasterBeat = masterBeat;
    }

    private readonly PropertyChangedEventHandler _onBPMChanged;
    private readonly TransactionManager _transactions;
    private readonly ModulatorPlayheadReader _playheads;

    public Timing Timing { get; set; }
    public GenericValue<int> BeatIndex { get; set; }

    public GenericValue<float> Center { get; set; }
    public GenericValue<float> Width { get; set; }

    public abstract double PlayheadAt(double elapsedMilliseconds);

    // The start of the first loop that the engine gave, and the time that it was taken. Both are times of the clock of the Studio.
    private double _startMilliseconds;
    private double _startTakenAt = double.NegativeInfinity;

    // The time since the first loop started: from the engine, else from its last place, else since the last Resync.
    // The last tick can come just before the Resync. That time counts as the Resync.
    protected double TimeSinceStart(double elapsedMilliseconds)
    {
        TakeStart(elapsedMilliseconds);
        var start = ResyncMilliseconds;
        if (IsAfterResync(_startTakenAt))
            start = _startMilliseconds;

        return Math.Max(0, elapsedMilliseconds - start);
    }

    // A place that the engine gave before the last Resync does not count.
    protected bool IsAfterResync(double takenAtMilliseconds) => takenAtMilliseconds > ResyncMilliseconds;

    protected double ResyncMilliseconds => AnimatedDouble?.ResyncMilliseconds ?? 0;

    private void TakeStart(double elapsedMilliseconds)
    {
        if (Timing.Timebase.Value != Timebase.Seconds)
            return;

        var length = Timing.LengthMilliseconds(AnimatedDouble);
        if (!(length > 0) || EnginePlayheadSince(ResyncMilliseconds, elapsedMilliseconds) is not { } playhead)
            return;

        _startMilliseconds = elapsedMilliseconds - playhead.AgeMilliseconds - (playhead.Cycle + playhead.Phase) * length;
        _startTakenAt = elapsedMilliseconds;
    }

    // The playhead of the engine, or null when its message came before the start. In Pause the engine holds, so the returned age is 0.
    protected ModulatorPlayhead EnginePlayheadSince(double startMilliseconds, double elapsedMilliseconds)
    {
        var playhead = _playheads.PlayheadOf(ID);
        if (playhead is null || elapsedMilliseconds - playhead.AgeMilliseconds <= startMilliseconds)
            return null;

        if (_masterBeat is not { Pause.Value: true })
            return playhead;

        return playhead with { AgeMilliseconds = 0 };
    }

    private IAnimatedDouble _animatedDouble;
    public IAnimatedDouble AnimatedDouble
    {
        get => _animatedDouble;
        set
        {
            _animatedDouble = value;
            OnPropertyChanged();
        }
    }

    private void UpdateAnimatedDouble()
    {
        if (_masterBeat?.AnimatedDoubleProvider is null)
            return;
        int index = BeatIndex.Value + _masterBeat.BeatIndex.Value;
        var resolved = _masterBeat.AnimatedDoubleProvider(index);

        if (ReferenceEquals(resolved, _animatedDouble))
            return;
        AnimatedDouble = resolved;
    }

    private MasterBeat _masterBeat;
    public MasterBeat MasterBeat
    {
        get => _masterBeat;
        set
        {
            if (_masterBeat is not null)
            {
                _masterBeat.BeatIndex.PropertyChanged -= _onBPMChanged;
                _masterBeat.PropertyChanged -= _onBPMChanged;
            }
            _masterBeat = value;
            if (_masterBeat is not null)
            {
                _masterBeat.BeatIndex.PropertyChanged += _onBPMChanged;
                _masterBeat.PropertyChanged += _onBPMChanged;
                UpdateAnimatedDouble();
            }
            OnPropertyChanged(nameof(BPM));
        }
    }

    public float BPM
    {
        get
        {
            var periods = MasterBeat.Periods;
            var index = Math.Clamp(BeatIndex.Value + MasterBeat.BeatIndex.Value, 0, periods.Length - 1);
            return MasterBeat.BpmOf(periods[index]);
        }
    }

    private const int MaxIndex = 4;
    private const int MinIndex = -4;

    [RelayCommand(CanExecute = nameof(CanMultiply))]
    public void Multiply() => StepRate(-1);

    public bool CanMultiply() => BeatIndex.Value > MinIndex;

    [RelayCommand(CanExecute = nameof(CanDivide))]
    public void Divide() => StepRate(1);

    public bool CanDivide() => BeatIndex.Value < MaxIndex;

    // The commands ask again if they can act on the index.
    private void OnBeatIndexChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(GenericValue<int>.Value))
            return;
        MultiplyCommand.NotifyCanExecuteChanged();
        DivideCommand.NotifyCanExecuteChanged();
    }

    private void StepRate(int indexChange)
    {
        int index = Math.Clamp(BeatIndex.Value + indexChange, MinIndex, MaxIndex);
        if (index == BeatIndex.Value)
            return;

        _transactions.RecordAsOneStep(this, () => BeatIndex.Value = index);
    }

    public virtual void Dispose()
    {
        BeatIndex.PropertyChanged -= _onBPMChanged;
        BeatIndex.PropertyChanged -= OnBeatIndexChanged;
        if (_masterBeat is not null)
        {
            _masterBeat.BeatIndex.PropertyChanged -= _onBPMChanged;
            _masterBeat.PropertyChanged -= _onBPMChanged;
        }
        AnimatedDouble = null;
    }
}
