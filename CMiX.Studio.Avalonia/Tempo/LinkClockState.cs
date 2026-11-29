// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tempo
{
    public sealed partial class LinkClockState : ClockSourceState
    {
        // The length of one bar in beats.
        [ObservableProperty]
        private int quantum = 4;

        // True when start and stop go to the other peers and come from them.
        [ObservableProperty]
        private bool syncStartStop;
    }
}
