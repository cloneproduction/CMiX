// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Tempo;

public partial class MasterBeat : ReceivableControl, IControl
{
    public MasterBeat(GenericValue<int> index,
                      GenericValue<float> period,
                      GenericValue<int> beatIndex,
                      GenericValue<bool> pause,
                      CMiXButton resync,
                      TransactionManager transactions,
                      TimeProvider time)
    {
        Index = index;
        Period = period;
        BeatIndex = beatIndex;
        Pause = pause;
        Resync = resync;

        Periods = new float[MasterBeatModel.PeriodCount];
        tapTimes = [];

        // The default model gives the start values. The values are inactive until the end of the constructor.
        FromModel(new MasterBeatModel());
        Index.SetDefaults();
        Period.SetDefaults();
        BeatIndex.SetDefaults();
        Pause.SetDefaults();

        _transactions = transactions;
        _time = time;

        Period.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<float>.Value))
                OnPropertyChanged(nameof(BPM));
        };

        Index.PropertyChanged += OnIndexChanged;

        Index.Activate();
        Period.Activate();
        BeatIndex.Activate();
        Pause.Activate();
    }

    private readonly TransactionManager _transactions;
    private readonly TimeProvider _time;

    public Guid ID { get; set; } = Guid.NewGuid();
    public GenericValue<bool> Pause { get; set; }
    public CMiXButton Resync { get; set; }
    public GenericValue<int> Index { get; set; }
    public GenericValue<int> BeatIndex { get; set; }
    public GenericValue<float> Period { get; set; }
    public Func<int, IAnimatedDouble> AnimatedDoubleProvider { get; set; }


    private IAnimatedDouble _animatedDouble;
    public IAnimatedDouble AnimatedDouble
    {
        get => _animatedDouble;
        set
        {
            if (_animatedDouble is not null)
                _animatedDouble.PositionChanged -= OnAnimatedDoublePositionChanged;
            _animatedDouble = value;
            if (_animatedDouble is not null)
                _animatedDouble.PositionChanged += OnAnimatedDoublePositionChanged;
            OnPropertyChanged();
        }
    }

    // Cached because this runs on every beat clock tick and the string overload would allocate
    // a fresh event argument each time.
    private static readonly System.ComponentModel.PropertyChangedEventArgs AnimatedDoubleChangedArgs =
        new(nameof(AnimatedDouble));

    private void OnAnimatedDoublePositionChanged(object sender, EventArgs e)
    {
        OnPropertyChanged(AnimatedDoubleChangedArgs);
    }

    private readonly List<long> tapTimes;

    private const int MaxIndex = 3;
    private const int MinIndex = -3;

    public float[] Periods { get; set; }

    public float BPM
    {
        get => BpmOf(Period.Value);
        set
        {
            if (value <= 0)
                return;
            _transactions.RecordAsOneStep(this, () => UpdatePeriods(PeriodOf(value)));
            OnPropertyChanged(nameof(BPM));
        }
    }

    // Brings back the default tempo at the normal rate, as one undo step.
    [RelayCommand]
    private void ResetBpm() => _transactions.RecordAsOneStep(this, () => UpdatePeriods(Period.OriginalValue));

    // The beats per minute of a period in milliseconds, rounded to two decimals.
    public static float BpmOf(float period)
    {
        if (period <= 0)
            return 0f;
        return (float)Math.Round(60000f / period, 2);
    }

    // The period in milliseconds of a tempo in beats per minute.
    public static float PeriodOf(float bpm) => 60000f / bpm;

    private void ApplyPeriod(float period)
    {
        GeneratePeriods(period);
        OnPropertyChanged(nameof(BPM));
        OnPropertyChanged(nameof(Periods));
    }

    [RelayCommand(CanExecute = nameof(CanMultiply))]
    public void Multiply() => StepRate(-1);

    public bool CanMultiply() => Index.Value > MinIndex;

    [RelayCommand(CanExecute = nameof(CanDivide))]
    public void Divide() => StepRate(1);

    public bool CanDivide() => Index.Value < MaxIndex;

    // The commands ask again if they can act on the index.
    private void OnIndexChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(GenericValue<int>.Value))
            return;
        MultiplyCommand.NotifyCanExecuteChanged();
        DivideCommand.NotifyCanExecuteChanged();
    }

    private void StepRate(int indexChange)
    {
        int index = Math.Clamp(Index.Value + indexChange, MinIndex, MaxIndex);
        if (index == Index.Value)
            return;

        _transactions.RecordAsOneStep(this, () =>
        {
            Index.Value = index;
            int midIndex = index + MasterBeatModel.CenterIndex;
            BeatIndex.Value = midIndex;
            Period.Value = Periods[midIndex];
            OnPropertyChanged(nameof(BPM));
            OnPropertyChanged(nameof(Periods));
        });
    }


    [RelayCommand]
    public void Tap() => _transactions.RecordAsOneStep(this, () => UpdatePeriods(GetMasterPeriod()));

    private float GetMasterPeriod()
    {
        var now = _time.GetTimestamp();

        if (tapTimes.Count > 0 && _time.GetElapsedTime(tapTimes[^1], now).TotalMilliseconds > 5000)
        {
            tapTimes.Clear();
            return 0f;
        }

        tapTimes.Add(now);

        if (tapTimes.Count < 2)
            return 0f;
        // The average of the periods between the taps is the whole time divided by their count.
        return (float)(_time.GetElapsedTime(tapTimes[0], now).TotalMilliseconds / (tapTimes.Count - 1));
    }

    private void UpdatePeriods(float basePeriod)
    {
        if (basePeriod <= 0)
            return;
        Period.Value = basePeriod;
        Index.Value = 0;
        BeatIndex.Value = MasterBeatModel.CenterIndex;
        ApplyPeriod(basePeriod);
    }

    private void GeneratePeriods(float basePeriod)
    {
        float multiplier = 1f / 128f;
        for (int i = 0; i < Periods.Length; i++)
        {
            Periods[i] = multiplier * basePeriod;
            multiplier *= 2;
        }
    }

    public IControlModel ToModel() => new MasterBeatModel
    {
        Resync = (ButtonModel)Resync.ToModel(),
        Pause = (GenericValueModel<bool>)Pause.ToModel(),
        Index = (GenericValueModel<int>)Index.ToModel(),
        BeatIndex = (GenericValueModel<int>)BeatIndex.ToModel(),
        Period = (GenericValueModel<float>)Period.ToModel(),
        Periods = Periods.ToArray()
    };

    public void FromModel(IControlModel model)
    {
        var m = (MasterBeatModel)model;
        Resync.FromModel(m.Resync);
        Pause.FromModel(m.Pause);
        Index.FromModel(m.Index);
        BeatIndex.FromModel(m.BeatIndex);
        Period.FromModel(m.Period);

        // Keeps the saved table: a table made again from the period moves when the index is not zero.
        if (m.Periods is not null && m.Periods.Length == Periods.Length)
        {
            Periods = m.Periods.ToArray();
            OnPropertyChanged(nameof(BPM));
            OnPropertyChanged(nameof(Periods));
        }
        else
        {
            ApplyPeriod(Period.Value);
        }

    }
}
