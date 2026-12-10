// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tempo
{
    // The tempo strip of the master beat. The master beat is the only clock source that CMiX has now.
    // It holds the state and the commands that PanelTempo binds. TempoRoleRules gives the role states.
    public sealed class MasterBeatTempo : ObservableObject
    {
        private const int BarLength = 4;

        private readonly MasterBeat masterBeat;
        private IAnimatedDouble? pulse;
        private double lastPulse;
        private int beat;
        private double barFlash;

        // The part of the beat at which the bar started. A Resync gives a value that is not 0.
        private double barStart;
        private bool startsOnNextPulse;

        public MasterBeatTempo(MasterBeat masterBeat)
        {
            this.masterBeat = masterBeat;
            Sources = new[]
            {
                ClockSource.Ready("Internal", "Beat", TempoRole.Owner, null),
                ClockSource.Planned("Link (not available yet)", "ClockLink", TempoRole.Peer),
                ClockSource.Planned("MIDI (not available yet)", "ClockMidi", TempoRole.Follower)
            };
            ResyncCommand = new RelayCommand(Resync);
            NudgeEarlierCommand = new RelayCommand(() => { }, () => false);
            NudgeLaterCommand = new RelayCommand(() => { }, () => false);

            masterBeat.PropertyChanged += OnMasterBeatChanged;
            masterBeat.Index.PropertyChanged += (_, _) => OnPropertyChanged(nameof(RateText));
            masterBeat.Pause.PropertyChanged += (_, _) => OnPauseChanged();
            FollowPulse();
        }

        public IReadOnlyList<ClockSource> Sources { get; }

        // Only the first source is available, so the selection does not change.
        public ClockSource SelectedSource
        {
            get => Sources[0];
            set => OnPropertyChanged();
        }

        public TempoRole Role => SelectedSource.Role;

        // As a follower, the tempo of the input. Multiply and Divide do not change it.
        public float BPM
        {
            get => masterBeat.BPM;
            set => masterBeat.BPM = value;
        }

        // The value that a drag of the BPM field changes: one drag is one undo step.
        public object BpmSource => masterBeat.Period;

        // The CMiX rate that Multiply and Divide set: x2, /2, x4. Empty at the normal rate.
        public string RateText
        {
            get
            {
                // A lower index is a shorter period.
                var power = -masterBeat.Index.Value;
                if (power > 0)
                    return $"x{1 << power}";

                if (power < 0)
                    return $"/{1 << -power}";

                return string.Empty;
            }
        }

        public bool IsBpmEditable => TempoRoleRules.IsBpmEditable(Role);
        public bool IsBpmShared => TempoRoleRules.IsBpmShared(Role);
        public bool ShowsTap => TempoRoleRules.ShowsTap(Role);
        public bool ShowsNudge => TempoRoleRules.ShowsNudge(Role);
        public bool ShowsPeerCount => TempoRoleRules.ShowsPeerCount(Role);
        public bool ShowsSignal => TempoRoleRules.ShowsSignal(Role);

        public int PeerCount => 0;
        public ClockSignal Signal => ClockSignal.Locked;
        public bool IsSignalLost => TempoRoleRules.IsSignalLost(Role, Signal);
        public string StatusText => TempoRoleRules.StatusText(Role, PeerCount, Signal);

        // The beat in the bar of 4 beats, from 0 to 3.
        public int CurrentBeat => beat;

        // 1 at the start of a bar, then it falls to 0 during the first beat. 0 in Pause.
        public double BarFlash => Pause ? 0 : barFlash;

        public bool Pause
        {
            get => masterBeat.Pause.Value;
            set => masterBeat.Pause.Value = value;
        }

        public IRelayCommand TapCommand => masterBeat.TapCommand;
        public IRelayCommand ResyncCommand { get; }
        public IRelayCommand NudgeEarlierCommand { get; }
        public IRelayCommand NudgeLaterCommand { get; }
        public IRelayCommand MultiplyCommand => masterBeat.MultiplyCommand;
        public IRelayCommand DivideCommand => masterBeat.DivideCommand;

        // The press can come just before the next pulse. That pulse then starts the same beat 1.
        private void Resync()
        {
            masterBeat.Resync.ClickCommand.Execute(null);

            barStart = BeatDone();
            startsOnNextPulse = barStart > 0.5;

            ShowBeat(0);
            ShowFlash(1);
        }

        private void OnPauseChanged()
        {
            OnPropertyChanged(nameof(Pause));
            OnPropertyChanged(nameof(BarFlash));
        }

        private void OnMasterBeatChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MasterBeat.BPM))
                OnPropertyChanged(nameof(BPM));

            if (e.PropertyName == nameof(MasterBeat.AnimatedDouble))
                FollowPulse();
        }

        // The master beat changes its animation with the period. The subscription also starts the animation.
        private void FollowPulse()
        {
            if (ReferenceEquals(pulse, masterBeat.AnimatedDouble))
                return;

            if (pulse != null)
                pulse.PositionChanged -= OnPulse;

            pulse = masterBeat.AnimatedDouble;

            if (pulse != null)
                pulse.PositionChanged += OnPulse;
        }

        // The pulse jumps up on each new beat. In Pause the pads and the flash stop.
        private void OnPulse(object? sender, EventArgs e)
        {
            var position = pulse?.AnimationPosition ?? 0;
            var isNewBeat = position > lastPulse;
            lastPulse = position;

            if (Pause)
                return;

            if (isNewBeat)
                StartBeat();

            ShowFlash(FlashNow());
        }

        private void StartBeat()
        {
            // The bar started before this pulse: the pulse is the one of beat 1.
            if (startsOnNextPulse)
            {
                startsOnNextPulse = false;
                barStart -= 1;
                return;
            }

            var next = (beat + 1) % BarLength;
            if (next == 0)
                barStart = 0;

            ShowBeat(next);
        }

        // The flash falls to 0 in half a beat.
        private double FlashNow()
        {
            if (beat != 0)
                return 0;

            var sinceStart = BeatDone() - barStart;
            return Math.Clamp(1 - sinceStart * 2, 0, 1);
        }

        // The part of the beat that is done, from 0 to 1.
        private double BeatDone() => 1 - Math.Sqrt(pulse?.AnimationPosition ?? 1);

        private void ShowBeat(int value)
        {
            beat = value;
            OnPropertyChanged(nameof(CurrentBeat));
        }

        private void ShowFlash(double value)
        {
            barFlash = value;
            OnPropertyChanged(nameof(BarFlash));
        }
    }
}
