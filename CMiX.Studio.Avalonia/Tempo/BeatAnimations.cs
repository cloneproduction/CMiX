// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Threading;
using CMiX.Core.Animations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tempo
{
    public class BeatAnimations : ObservableObject
    {
        private readonly Stopwatch _stopwatch = new();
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
            // Only the period notification is listened for. The second clause used to also test for
            // BeatIndex, which the master beat never raises for itself: its BeatIndex is a
            // GenericValue that raises on its own instance. Nothing is lost by dropping it, since
            // every path that moves the index raises the period change on the way through.
            _masterBeat.PropertyChanged += OnMasterBeatChanged;

            MakeStoryBoard(_masterBeat.Periods);
            _masterBeat.AnimatedDoubleProvider = AnimatedDoubleAt;
            UpdateAnimatedDouble();
        }

        private void OnMasterBeatChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(MasterBeat.Periods))
                return;

            // Raised by a tap, a BPM entry and a load, which change the period table, and by a
            // multiply or a divide, which only move the index into it. MakeStoryBoard leaves a
            // matching table standing, so a tempo click ends up only repointing the master beat
            // at another slot of the storyboard it already has.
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
            {
                _masterBeat.AnimatedDouble = AnimatedDoubles[midIndex];
            }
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
                var animatedDouble = new AnimatedDouble(periods[i]);
                animatedDouble.ObservationStarted += OnObservationStarted;
                AnimatedDoubles.Add(animatedDouble);
            }

            _stopwatch.Restart();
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

        private void OnObservationStarted(object? sender, EventArgs e)
        {
            if (!_timer.IsEnabled)
                _timer.Start();
        }

        private void StartIfObserved()
        {
            foreach (var animatedDouble in AnimatedDoubles)
            {
                if (!animatedDouble.IsObserved) continue;
                if (!_timer.IsEnabled) _timer.Start();
                return;
            }
        }

        private void OnTick(object? sender, EventArgs e)
        {
            var elapsedMs = _stopwatch.Elapsed.TotalMilliseconds;
            var anyObserved = false;

            foreach (var animatedDouble in AnimatedDoubles)
            {
                if (!animatedDouble.IsObserved)
                    continue;

                anyObserved = true;

                if (animatedDouble.Period <= 0)
                    continue;

                var frac = elapsedMs % animatedDouble.Period / animatedDouble.Period;
                animatedDouble.AnimationPosition = (1 - frac) * (1 - frac);
            }

            if (!anyObserved)
                _timer.Stop();
        }
    }
}
