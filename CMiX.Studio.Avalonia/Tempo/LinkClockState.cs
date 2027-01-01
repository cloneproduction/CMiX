// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Tempo;

public sealed partial class LinkClockState : ClockSourceState
{
    private const int DefaultQuantum = 4;

    // The length of one bar in beats.
    [ObservableProperty]
    private int quantum = DefaultQuantum;

    [RelayCommand]
    private void ResetQuantum() => Quantum = DefaultQuantum;

    // True when start and stop go to the other peers and come from them.
    [ObservableProperty]
    private bool syncStartStop;

    [RelayCommand]
    private void ResetSyncStartStop() => SyncStartStop = false;
}
