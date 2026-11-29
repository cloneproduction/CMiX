// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tempo
{
    // The state and the commands that PanelTempo binds. TempoRoleRules gives the role states.
    public interface ITempoStrip : INotifyPropertyChanged
    {
        IReadOnlyList<ClockSource> Sources { get; }
        ClockSource SelectedSource { get; set; }
        TempoRole Role { get; }

        // As a follower, the tempo of the input. Multiply and Divide do not change it.
        float BPM { get; set; }

        // The value that a drag of the BPM field changes.
        object BpmSource { get; }

        // The CMiX rate that Multiply and Divide set: x2, /2, x4. Empty at the normal rate.
        string RateText { get; }

        bool IsBpmEditable { get; }
        bool IsBpmShared { get; }
        bool ShowsTap { get; }
        bool ShowsNudge { get; }
        bool ShowsPeerCount { get; }
        bool ShowsSignal { get; }

        int PeerCount { get; }
        ClockSignal Signal { get; }
        bool IsSignalLost { get; }
        string StatusText { get; }

        // The beat in the bar of 4 beats, from 0 to 3.
        int CurrentBeat { get; }

        // 1 at the start of a bar, then it falls to 0 during the first beat. 0 in Pause.
        double BarFlash { get; }

        bool Pause { get; set; }

        IRelayCommand TapCommand { get; }
        IRelayCommand ResyncCommand { get; }
        IRelayCommand NudgeEarlierCommand { get; }
        IRelayCommand NudgeLaterCommand { get; }
        IRelayCommand MultiplyCommand { get; }
        IRelayCommand DivideCommand { get; }
    }
}
