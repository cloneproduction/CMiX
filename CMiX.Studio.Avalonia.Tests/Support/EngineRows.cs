// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Studio.Avalonia.Shell.Networking;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The engines that a test of the lines shows.
internal static class EngineRows
{
    public const long Gigabyte = 1024L * 1024 * 1024;

    public static EngineReport Report => new()
    {
        GpuPercent = 73,
        VramUsed = (long)(5.7 * Gigabyte),
        VramTotal = 24 * Gigabyte,
        CpuPercent = 11,
        SlowestFrame = 20,
        FramesPerSecond = 60
    };

    // The longest numbers that a line must show.
    public static EngineReport LongestReport => new()
    {
        GpuPercent = 100,
        VramUsed = 24 * Gigabyte,
        VramTotal = 24 * Gigabyte,
        CpuPercent = 100,
        SlowestFrame = 4999,
        FramesPerSecond = 120
    };

    // The main loop made no frame for this time.
    public static EngineReport FrozenReport(int seconds) => Report with { SlowestFrame = seconds * 1000, FramesPerSecond = 0 };

    // Each load at one part of its limit.
    public static EngineReport LoadedReport(double percent) =>
        Report with { GpuPercent = percent, CpuPercent = percent, VramUsed = (long)(percent * 10), VramTotal = 1000 };

    public static EngineRow Running(string name) => Running(name, Report);

    public static EngineRow Running(string name, EngineReport? report) => new() { Name = name, Host = "PC-1", State = EngineState.Running, Report = report };

    public static EngineRow InState(EngineState state)
    {
        var row = Running("DL-WALL-01");
        row.State = state;
        return row;
    }

    public static void ShowLate(EngineRow row, int seconds)
    {
        row.Age = TimeSpan.FromSeconds(seconds);
        row.State = EngineState.Late;
    }

    public static void ShowFrozen(EngineRow row, int seconds)
    {
        row.Report = FrozenReport(seconds);
        row.State = EngineState.Frozen;
    }

    // As EngineList: a lost engine has no report.
    public static void ShowLost(EngineRow row, int seconds)
    {
        row.Report = null;
        row.Age = TimeSpan.Zero;
        row.LostFor = TimeSpan.FromSeconds(seconds);
        row.State = EngineState.Lost;
    }
}
