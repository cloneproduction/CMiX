// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tempo
{
    public sealed partial class MidiClockState : ClockSourceState
    {
        public ObservableCollection<string> InputPorts { get; } = new();

        // Null when no port is selected.
        [ObservableProperty]
        private string? selectedInputPort;
    }
}
