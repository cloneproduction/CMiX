// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// One engine of the show. EngineList writes it. It stays the same object when the engine is lost, comes back or restarts.
public sealed class EngineRow : ObservableObject
{
    // A load from here on is near the limit of the machine.
    public const double HighLoadPercent = 90;

    // In milliseconds. A frame this long shows in seconds. With no frame for this time, the engine is frozen.
    public const double FrozenLimit = 5000;

    private const double BytesPerGigabyte = 1024.0 * 1024 * 1024;

    private string name = string.Empty;
    private string host = string.Empty;
    private bool isNameShared;
    private EngineState state;
    private EngineReport? report;
    private TimeSpan age;
    private TimeSpan lostFor;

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

    // A lost engine and an engine of another version show no numbers. The numbers of an old reading say nothing.
    private EngineReport? ShownReport
    {
        get
        {
            if (State is EngineState.Running or EngineState.Late or EngineState.Frozen)
                return Report;

            return null;
        }
    }

    public double? GpuPercent => ShownReport?.GpuPercent;

    public double? CpuPercent => ShownReport?.CpuPercent;

    public double? VramGigabytes
    {
        get
        {
            if (VramTotalGigabytes is null)
                return null;

            return ShownReport?.VramUsed / BytesPerGigabyte;
        }
    }

    // Null too when the card says 0: no load can be a part of it.
    public double? VramTotalGigabytes
    {
        get
        {
            if (ShownReport?.VramTotal is > 0 and var total)
                return total / BytesPerGigabyte;

            return null;
        }
    }

    // In milliseconds.
    public double? SlowestFrame => ShownReport?.SlowestFrame;

    public string? SlowestFrameText
    {
        get
        {
            if (SlowestFrame is not { } milliseconds)
                return null;
            if (milliseconds >= FrozenLimit)
                return string.Format(CultureInfo.CurrentCulture, "{0:0} s", milliseconds / 1000);

            return string.Format(CultureInfo.CurrentCulture, "{0:0} ms", milliseconds);
        }
    }

    // A late engine shows how late it is in this place.
    public double? FramesPerSecond
    {
        get
        {
            if (IsLate)
                return null;

            return ShownReport?.FramesPerSecond;
        }
    }

    public bool IsGpuHigh => GpuPercent >= HighLoadPercent;

    public bool IsCpuHigh => CpuPercent >= HighLoadPercent;

    public bool IsVramHigh => VramGigabytes / VramTotalGigabytes * 100 >= HighLoadPercent;

    public bool IsUnknown => State == EngineState.Unknown;

    // With no frame, the slowest frame is the time since the last one.
    internal bool HasNoFrames => Report is { FramesPerSecond: 0, SlowestFrame: >= FrozenLimit };

    public bool IsFrozen => State == EngineState.Frozen;

    public bool IsLate => State == EngineState.Late;

    public bool IsOtherVersion => State == EngineState.OtherVersion;

    public bool IsLost => State == EngineState.Lost;

    // The engine runs, and it does not have the last edits of the project.
    public bool IsUnsynced => IsLate || IsFrozen || IsOtherVersion;

    public int LateSeconds => SecondsOf(Age);

    public int LostSeconds => SecondsOf(LostFor);

    // The timers come some milliseconds early or late, so a rounded time counts each second.
    private static int SecondsOf(TimeSpan time) => (int)Math.Round(time.TotalSeconds);

    // The times are times since the start of EngineList.
    internal string PeerID { get; set; } = string.Empty;

    internal StreamPosition LastAppliedId { get; set; }

    // The first reading with this PeerID.
    internal TimeSpan AppearedAt { get; set; }

    internal TimeSpan LastSeenAt { get; set; }

    // The age counts from here at the earliest.
    internal TimeSpan AgeStart { get; set; }

    // The state of the last line of the Log. Running when no line waits for a return.
    internal EngineState LoggedState { get; set; } = EngineState.Running;

    internal bool IsPrimary => Report is { IsPrimary: true };

    internal bool IsSameEngine(string otherName, string otherHost) => Name == otherName && Host == otherHost;

    private void NotifyState()
    {
        OnPropertyChanged(nameof(IsUnknown));
        OnPropertyChanged(nameof(IsLate));
        OnPropertyChanged(nameof(IsFrozen));
        OnPropertyChanged(nameof(IsOtherVersion));
        OnPropertyChanged(nameof(IsLost));
        OnPropertyChanged(nameof(IsUnsynced));
        NotifyNumbers();
    }

    private void NotifyNumbers()
    {
        OnPropertyChanged(nameof(GpuPercent));
        OnPropertyChanged(nameof(CpuPercent));
        OnPropertyChanged(nameof(VramTotalGigabytes));
        OnPropertyChanged(nameof(VramGigabytes));
        OnPropertyChanged(nameof(SlowestFrame));
        OnPropertyChanged(nameof(SlowestFrameText));
        OnPropertyChanged(nameof(FramesPerSecond));
        OnPropertyChanged(nameof(IsGpuHigh));
        OnPropertyChanged(nameof(IsCpuHigh));
        OnPropertyChanged(nameof(IsVramHigh));
    }
}
