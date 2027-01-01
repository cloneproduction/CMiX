// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;
using CMiX.UI.Popups.Frames;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tempo;

// The tempo strip of the master beat. The master beat is the only clock source that CMiX has now.
// It holds the state and the commands that PanelTempo binds. TempoRoleRules gives the role states.
public sealed class MasterBeatTempo : ObservableObject
{
    private const int BarLength = 4;

    private readonly MasterBeat masterBeat;
    private readonly BeatAnimations beatAnimations;
    private IAnimatedDouble? pulse;
    private int beat;
    private double barFlash;

    public MasterBeatTempo(MasterBeat masterBeat, BeatAnimations beatAnimations, LanguageWatcher languageWatcher)
    {
        this.masterBeat = masterBeat;
        this.beatAnimations = beatAnimations;
        Sources =
        [
            ClockSource.Ready("Internal", "Beat", TempoRole.Owner, null),
            ClockSource.Planned("Link (not available yet)", "ClockLink", TempoRole.Peer),
            ClockSource.Planned("MIDI (not available yet)", "ClockMidi", TempoRole.Follower)
        ];
        ResyncCommand = new RelayCommand(Resync);
        NudgeEarlierCommand = new RelayCommand(() => { }, () => false);
        NudgeLaterCommand = new RelayCommand(() => { }, () => false);

        masterBeat.PropertyChanged += OnMasterBeatChanged;
        masterBeat.Index.PropertyChanged += (_, _) => OnPropertyChanged(nameof(RateText));
        masterBeat.Pause.PropertyChanged += (_, _) => OnPauseChanged();
        beatAnimations.PropertyChanged += OnBeatAnimationsChanged;
        languageWatcher.Changed += OnLanguageChanged;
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

    // The pulse raises no event in Pause, so this comes from the beat clock.
    public bool IsEngineBeatLost => beatAnimations.IsEngineBeatLost;

    public TipContent ResyncTip
    {
        get
        {
            if (IsEngineBeatLost)
                return new TipContent(UiText.Of("Resync"), Reason: UiText.Of("No beat from the engine"));

            return new TipContent(UiText.Of("Resync"));
        }
    }

    // The beat in the bar of 4 beats, from 0 to 3.
    public int CurrentBeat => beat;

    // 1 at the start of a bar, then it falls to 0 during the first beat. 0 in Pause.
    public double BarFlash => Pause ? 0 : barFlash;

    public bool Pause
    {
        get => masterBeat.Pause.Value;
        set => masterBeat.Pause.Value = value;
    }

    public IRelayCommand ResetBpmCommand => masterBeat.ResetBpmCommand;
    public IRelayCommand TapCommand => masterBeat.TapCommand;
    public IRelayCommand ResyncCommand { get; }
    public IRelayCommand NudgeEarlierCommand { get; }
    public IRelayCommand NudgeLaterCommand { get; }
    public IRelayCommand MultiplyCommand => masterBeat.MultiplyCommand;
    public IRelayCommand DivideCommand => masterBeat.DivideCommand;

    // A Resync starts the beat clock again, so beat 1 shows now, before the next tick.
    private void Resync()
    {
        masterBeat.Resync.ClickCommand.Execute(null);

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

    private void OnBeatAnimationsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(BeatAnimations.IsEngineBeatLost))
            return;

        OnPropertyChanged(nameof(IsEngineBeatLost));
        OnPropertyChanged(nameof(ResyncTip));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(ResyncTip));
    }

    // The master beat changes its animation with the period. The subscription also starts the animation.
    private void FollowPulse()
    {
        if (ReferenceEquals(pulse, masterBeat.AnimatedDouble))
            return;

        if (pulse is not null)
            pulse.PositionChanged -= OnPulse;

        pulse = masterBeat.AnimatedDouble;

        if (pulse is not null)
            pulse.PositionChanged += OnPulse;
    }

    // In Pause the pads and the flash stop.
    private void OnPulse(object? sender, EventArgs e)
    {
        if (pulse is null || Pause)
            return;

        ShowBeat(pulse.Loops % BarLength);
        ShowFlash(FlashAt(pulse.Phase));
    }

    // The flash falls to 0 in the first half of beat 1. The other beats have no flash.
    private double FlashAt(double beatDone)
    {
        if (beat != 0)
            return 0;

        return Math.Clamp(1 - beatDone * 2, 0, 1);
    }

    private void ShowBeat(int value)
    {
        if (beat == value)
            return;

        beat = value;
        OnPropertyChanged(nameof(CurrentBeat));
    }

    private void ShowFlash(double value)
    {
        barFlash = value;
        OnPropertyChanged(nameof(BarFlash));
    }
}
