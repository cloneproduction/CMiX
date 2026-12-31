// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Threading;
using CMiX.Core.Tempo;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tempo;

public class BeatAnimations : ObservableObject
{
    private readonly DispatcherTimer _timer;
    private readonly MasterBeat _masterBeat;
    private readonly TimeProvider _time;
    private readonly MasterBeatReader _engineBeat;

    // The time that the clock ran before the last start, and the timestamp of that start. Null while the clock holds.
    private double _heldMilliseconds;
    private long? _startedAt;

    // The beats that were played at a time of the clock, and the last good period of the master beat in milliseconds.
    private double _beats;
    private double _beatsAtMilliseconds;
    private double _beatPeriod;
    private bool _beatsRun;

    private double _resyncMilliseconds;

    public BeatAnimations(MasterBeat masterBeat, TimeProvider time, MasterBeatReader engineBeat)
    {
        _masterBeat = masterBeat;
        _time = time;
        _engineBeat = engineBeat;
        AnimatedDoubles = [];
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
        _timer.Stop();
    }

    public ObservableCollection<AnimatedDouble> AnimatedDoubles { get; set; }

    // The host calls this once, before a view model reads MasterBeat.AnimatedDouble.
    public void Attach()
    {
        _masterBeat.PropertyChanged += OnMasterBeatChanged;
        _masterBeat.Resync.Click += OnResync;
        _masterBeat.Pause.PropertyChanged += OnPauseChanged;
        _masterBeat.Period.PropertyChanged += OnPeriodChanged;

        ApplyPeriod();
        ApplyPause();
        MakeStoryBoard(_masterBeat.Periods);
        _masterBeat.AnimatedDoubleProvider = AnimatedDoubleAt;
        UpdateAnimatedDouble();
    }

    private void OnMasterBeatChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MasterBeat.Periods))
            return;

        // A multiply or a divide moves only the index, and MakeStoryBoard keeps a storyboard with the same periods.
        MakeStoryBoard(_masterBeat.Periods);
        UpdateAnimatedDouble();
    }

    private void OnPauseChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MasterBeat.Pause.Value))
            ApplyPause();
    }

    private void OnPeriodChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MasterBeat.Period.Value))
            ApplyPeriod();
    }

    // Moves the beats to this moment with the old period, so the place in the beat stays. A period that is not positive holds the beats.
    private void ApplyPeriod()
    {
        var clockMilliseconds = ClockMilliseconds;
        _beats = BeatsAt(clockMilliseconds);
        _beatsAtMilliseconds = clockMilliseconds;

        _beatsRun = IsLength(_masterBeat.Period.Value);
        if (_beatsRun)
            _beatPeriod = _masterBeat.Period.Value;
    }

    private static bool IsLength(float period) => float.IsFinite(period) && period > 0;

    private double BeatsAt(double clockMilliseconds)
    {
        if (!_beatsRun)
            return _beats;
        return _beats + (clockMilliseconds - _beatsAtMilliseconds) / _beatPeriod;
    }

    // Pause holds the clock. The pulse and every playhead hold with it.
    private void ApplyPause()
    {
        if (_masterBeat.Pause.Value)
        {
            _heldMilliseconds = ClockMilliseconds;
            _startedAt = null;
            return;
        }

        _startedAt ??= _time.GetTimestamp();
    }

    private IAnimatedDouble? AnimatedDoubleAt(int index)
    {
        if (index >= 0 && index < AnimatedDoubles.Count)
            return AnimatedDoubles[index];

        return null;
    }

    private void UpdateAnimatedDouble()
    {
        int midIndex = _masterBeat.Index.Value + MasterBeatModel.CenterIndex;
        if (AnimatedDoubles.Count > midIndex)
            _masterBeat.AnimatedDouble = AnimatedDoubles[midIndex];
    }

    // A table with a period that is not positive keeps the storyboard on screen.
    public void MakeStoryBoard(float[] periods)
    {
        if (MatchesCurrentStoryBoard(periods) || !Array.TrueForAll(periods, IsLength))
            return;

        foreach (var animatedDouble in AnimatedDoubles)
            animatedDouble.ObservationStarted -= OnObservationStarted;

        AnimatedDoubles.Clear();

        ApplyPause();
        var clockMilliseconds = ClockMilliseconds;
        var beats = BeatsAt(clockMilliseconds);

        for (var i = 0; i < periods.Length; i++)
        {
            var animatedDouble = new AnimatedDouble(periods[i])
            {
                ResyncMilliseconds = _resyncMilliseconds,
                IsEngineBeatLost = IsEngineBeatLost,
            };
            animatedDouble.Tick(clockMilliseconds, LoopsOf(animatedDouble, beats));
            animatedDouble.ObservationStarted += OnObservationStarted;
            AnimatedDoubles.Add(animatedDouble);
        }

        StartIfObserved();
    }

    private double LoopsOf(AnimatedDouble animatedDouble, double beats) => beats * (_beatPeriod / animatedDouble.Period);

    private bool MatchesCurrentStoryBoard(float[] periods)
    {
        if (periods is null || periods.Length != AnimatedDoubles.Count)
            return false;

        for (var i = 0; i < periods.Length; i++)
        {
            if (AnimatedDoubles[i].Period != periods[i])
                return false;
        }

        return true;
    }

    public bool IsRunning => _timer.IsEnabled;

    // The state at the last tick. A change goes to every beat, also to one that nothing observes.
    private bool _isEngineBeatLost;
    public bool IsEngineBeatLost
    {
        get => _isEngineBeatLost;
        private set
        {
            if (!SetProperty(ref _isEngineBeatLost, value))
                return;

            foreach (var animatedDouble in AnimatedDoubles)
                animatedDouble.IsEngineBeatLost = value;
        }
    }

    // The time that the clock ran, in milliseconds. It holds in Pause and never goes back.
    public double ClockMilliseconds
    {
        get
        {
            if (_startedAt is not { } startedAt)
                return _heldMilliseconds;
            return _heldMilliseconds + _time.GetElapsedTime(startedAt).TotalMilliseconds;
        }
    }

    private void OnObservationStarted(object? sender, EventArgs e)
    {
        if (!_timer.IsEnabled)
            _timer.Start();
    }

    private void StartIfObserved()
    {
        foreach (var animatedDouble in AnimatedDoubles)
        {
            if (!animatedDouble.IsObserved)
                continue;
            if (!_timer.IsEnabled)
                _timer.Start();
            return;
        }
    }

    // A resync starts the beats and the loops in Seconds again from now, as the engine does.
    private void OnResync(object source, EventArgs args)
    {
        _beats = 0;
        _beatsAtMilliseconds = ClockMilliseconds;
        _resyncMilliseconds = _beatsAtMilliseconds;
        foreach (var animatedDouble in AnimatedDoubles)
            animatedDouble.ResyncMilliseconds = _resyncMilliseconds;
    }

    private void OnTick(object? sender, EventArgs e) => Tick();

    // Takes the beats of the engine, else the clock of the Studio goes on. Gives the time and the loops to every observed beat.
    public void Tick()
    {
        var clockMilliseconds = ClockMilliseconds;
        var engineBeats = _engineBeat.Beats();
        _beats = engineBeats ?? BeatsAt(clockMilliseconds);
        _beatsAtMilliseconds = clockMilliseconds;
        IsEngineBeatLost = engineBeats is null && _engineBeat.IsLost();
        var anyObserved = false;

        foreach (var animatedDouble in AnimatedDoubles)
        {
            if (!animatedDouble.IsObserved)
                continue;

            anyObserved = true;
            animatedDouble.Tick(clockMilliseconds, LoopsOf(animatedDouble, _beats));
        }

        if (!anyObserved)
            _timer.Stop();
    }
}
