// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Foundation.Networking.Store;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// One engine of the show. EngineList writes it. It stays the same object when the engine is lost, comes back or restarts.
public sealed partial class EngineRow : ObservableObject
{
    private string name = string.Empty;
    private string host = string.Empty;
    private bool isNameShared;
    private EngineState state;
    private EngineReport? report;
    private TimeSpan age;
    private TimeSpan lostFor;
    private bool isSought;

    internal EngineRow()
    {
    }

    public string Name
    {
        get => name;
        internal set
        {
            if (SetProperty(ref name, value))
                OnPropertyChanged(nameof(ShownName));
        }
    }

    // The name of the machine.
    public string Host
    {
        get => host;
        internal set
        {
            if (SetProperty(ref host, value))
                OnPropertyChanged(nameof(ShownName));
        }
    }

    // True when another line has the same name.
    public bool IsNameShared
    {
        get => isNameShared;
        internal set
        {
            if (SetProperty(ref isNameShared, value))
                OnPropertyChanged(nameof(ShownName));
        }
    }

    // The machine follows a name that two lines have: DL-WALL-01 (PC-12).
    public string ShownName
    {
        get
        {
            if (IsNameShared)
                return $"{Name} ({Host})";

            return Name;
        }
    }

    public EngineState State
    {
        get => state;
        internal set
        {
            if (SetProperty(ref state, value))
                NotifyState();
        }
    }

    // True for a moment. Then the line of the engine comes into view.
    public bool IsSought
    {
        get => isSought;
        internal set => SetProperty(ref isSought, value);
    }

    // The numbers of the last reading. Null when the engine gives none or is not in the reading. A number in it can be null too.
    public EngineReport? Report
    {
        get => report;
        internal set
        {
            if (SetProperty(ref report, value))
                NotifyNumbers();
        }
    }

    // How long the engine is behind the stream, at the last reading.
    public TimeSpan Age
    {
        get => age;
        internal set
        {
            if (SetProperty(ref age, value))
                OnPropertyChanged(nameof(LateSeconds));
        }
    }

    // The time since the last reading with the engine. It counts while the engine is lost.
    public TimeSpan LostFor
    {
        get => lostFor;
        internal set
        {
            if (SetProperty(ref lostFor, value))
                OnPropertyChanged(nameof(LostSeconds));
        }
    }

    // The times are times since the start of EngineList.
    internal string PeerID { get; set; } = string.Empty;

    internal StreamPosition LastAppliedId { get; set; }

    // The first reading with this PeerID.
    internal TimeSpan AppearedAt { get; set; }

    internal TimeSpan LastSeenAt { get; set; }

    // The age counts from here at the earliest.
    internal TimeSpan AgeStart { get; set; }

    // True from the line of the Log that says the loss to the one that says the return.
    internal bool IsLossLogged { get; set; }

    internal bool IsPrimary => Report is { IsPrimary: true };

    internal bool IsSameEngine(string otherName, string otherHost) => Name == otherName && Host == otherHost;
}
