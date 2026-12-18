// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Threading;
using CMiX.Core.Tempo;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tempo
{
    public class BeatAnimations : ObservableObject
    {
        private readonly Stopwatch _stopwatch = new();
        private double _storyBoardStartMilliseconds;
        private double _resyncMilliseconds;
        private readonly DispatcherTimer _timer;
        private readonly MasterBeat _masterBeat;

        public BeatAnimations(MasterBeat masterBeat)
        {
            _masterBeat = masterBeat;
            AnimatedDoubles = new ObservableCollection<AnimatedDouble>();
            _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
            _timer.Stop();
        }

        public ObservableCollection<AnimatedDouble> AnimatedDoubles { get; set; }

        // The host calls this once, before a view model reads MasterBeat.AnimatedDouble.
        public void Attach()
        {
            _masterBeat.PropertyChanged += OnMasterBeatChanged;
            _masterBeat.Resync.Click += OnResync;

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

        private IAnimatedDouble? AnimatedDoubleAt(int index)
        {
            if (index >= 0 && index < AnimatedDoubles.Count)
                return AnimatedDoubles[index];

            return null;
        }

        private void UpdateAnimatedDouble()
        {
            int midIndex = _masterBeat.Index.Value + (_masterBeat.Periods.Length - 1) / 2;
            if (AnimatedDoubles.Count > midIndex)
                _masterBeat.AnimatedDouble = AnimatedDoubles[midIndex];
        }

        public void MakeStoryBoard(float[] periods)
        {
            if (MatchesCurrentStoryBoard(periods))
                return;

            foreach (var animatedDouble in AnimatedDoubles)
                animatedDouble.ObservationStarted -= OnObservationStarted;

            AnimatedDoubles.Clear();

            for (var i = 0; i < periods.Length; i++)
            {
                var animatedDouble = new AnimatedDouble(periods[i]) { ResyncMilliseconds = _resyncMilliseconds };
                animatedDouble.ObservationStarted += OnObservationStarted;
                AnimatedDoubles.Add(animatedDouble);
            }

            // The clock never goes back: a new storyboard only starts its phases again.
            _stopwatch.Start();
            _storyBoardStartMilliseconds = ClockMilliseconds;
            StartIfObserved();
        }

        private bool MatchesCurrentStoryBoard(float[] periods)
        {
            if (periods == null || periods.Length != AnimatedDoubles.Count)
                return false;

            for (var i = 0; i < periods.Length; i++)
            {
                if (AnimatedDoubles[i].Period != periods[i])
                    return false;
            }

            return true;
        }

        public bool IsRunning => _timer.IsEnabled;

        // The time of the clock in milliseconds since the first storyboard. It never goes back.
        public double ClockMilliseconds => _stopwatch.Elapsed.TotalMilliseconds;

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

        // A resync starts the phases of every beat and the loops in Seconds again from now, as the engine does.
        private void OnResync(object source, EventArgs args)
        {
            _storyBoardStartMilliseconds = ClockMilliseconds;
            _resyncMilliseconds = _storyBoardStartMilliseconds;
            foreach (var animatedDouble in AnimatedDoubles)
                animatedDouble.ResyncMilliseconds = _resyncMilliseconds;
        }

        private void OnTick(object? sender, EventArgs e) => Tick();

        // Gives the time of the clock to every observed beat.
        public void Tick()
        {
            var clockMilliseconds = ClockMilliseconds;
            var anyObserved = false;

            foreach (var animatedDouble in AnimatedDoubles)
            {
                if (!animatedDouble.IsObserved)
                    continue;

                anyObserved = true;
                animatedDouble.Tick(clockMilliseconds, _storyBoardStartMilliseconds);
            }

            if (!anyObserved)
                _timer.Stop();
        }
    }
}
