// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using CMiX.Foundation.Networking.Store;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// What the line of an engine shows. A number is null when the line does not show it.
public sealed partial class EngineRow
{
    // A load from here on is near the limit of the machine.
    public const double HighLoadPercent = 90;

    // In milliseconds. A frame this long shows in seconds. With no frame for this time, the engine is frozen.
    public const double FrozenLimit = 5000;

    private const double BytesPerGigabyte = 1024.0 * 1024 * 1024;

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
