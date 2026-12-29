// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Foundation.Networking.Store;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// What the line of an engine shows. A number is null when the line does not show it.
public sealed partial class EngineRow
{
    // A load from here on is near the limit of the machine.
    public const double HighLoadPercent = 90;

    private const double BytesPerGigabyte = 1024.0 * 1024 * 1024;

    // Only an engine that follows the project shows its numbers. The numbers of an old reading say nothing.
    private EngineReport? ShownReport
    {
        get
        {
            if (State is EngineState.Running or EngineState.Late)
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

    public bool IsLate => State == EngineState.Late;

    public bool IsOtherVersion => State == EngineState.OtherVersion;

    public bool IsLost => State == EngineState.Lost;

    // The engine runs, and it does not have the last edits of the project.
    public bool IsUnsynced => IsLate || IsOtherVersion;

    public int LateSeconds => SecondsOf(Age);

    public int LostSeconds => SecondsOf(LostFor);

    // The timers come some milliseconds early or late, so a rounded time counts each second.
    private static int SecondsOf(TimeSpan time) => (int)Math.Round(time.TotalSeconds);

    private void NotifyState()
    {
        OnPropertyChanged(nameof(IsUnknown));
        OnPropertyChanged(nameof(IsLate));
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
        OnPropertyChanged(nameof(FramesPerSecond));
        OnPropertyChanged(nameof(IsGpuHigh));
        OnPropertyChanged(nameof(IsCpuHigh));
        OnPropertyChanged(nameof(IsVramHigh));
    }
}
