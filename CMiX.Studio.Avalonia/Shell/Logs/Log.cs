// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.Threading;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Logs;

// Keeps the entries of the session. The footer shows the latest. A caller on any thread can add; the add runs on the UI thread.
public sealed partial class Log : ObservableObject
{
    public const int AllLimit = 100;
    public static readonly TimeSpan LatestDuration = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan LatestErrorDuration = TimeSpan.FromSeconds(10);

    private readonly TimeProvider time;
    private ITimer? latestTimer;
    private int latestVersion;

    // The entry that the footer shows. An Info or a Warning goes away after LatestDuration. An Error goes away after LatestErrorDuration.
    [ObservableProperty]
    private LogEntry? latest;

    public Log(TimeProvider time)
    {
        this.time = time;
    }

    // The entries of the session, newest last. Over AllLimit the oldest goes.
    public ObservableCollection<LogEntry> All { get; } = [];

    // The main window opens the Log window.
    public event EventHandler? ShowLogRequested;

    [RelayCommand]
    private void ShowLog() => ShowLogRequested?.Invoke(this, EventArgs.Empty);

    public void Info(string text) => Add(LogLevel.Info, text);

    public void Warning(string text) => Add(LogLevel.Warning, text);

    public void Error(string text) => Add(LogLevel.Error, text);

    // An error of an action of the user, shown in the footer and in a popup.
    public event EventHandler<LogEntry>? ErrorOfActionAdded;

    public void ErrorOfAction(string text) => RunOnUiThread(() =>
    {
        AddOnUiThread(LogLevel.Error, text);
        ErrorOfActionAdded?.Invoke(this, Latest!);
    });

    private void Add(LogLevel level, string text) => RunOnUiThread(() => AddOnUiThread(level, text));

    private void AddOnUiThread(LogLevel level, string text)
    {
        if (Latest is { } last && last.Level == level && last.Text == text)
            last.Count++;
        else
        {
            Latest = new LogEntry(level, text);
            All.Add(Latest);
            if (All.Count > AllLimit)
                All.RemoveAt(0);
        }

        StopLatestTimer();
        StartLatestTimer(DurationOf(level));
    }

    private static TimeSpan DurationOf(LogLevel level)
    {
        if (level == LogLevel.Error)
            return LatestErrorDuration;

        return LatestDuration;
    }

    private void StartLatestTimer(TimeSpan duration)
    {
        var version = ++latestVersion;
        latestTimer = time.CreateTimer(_ => RunOnUiThread(() => EndLatest(version)), null, duration, Timeout.InfiniteTimeSpan);
    }

    private void StopLatestTimer()
    {
        latestVersion++;
        latestTimer?.Dispose();
        latestTimer = null;
    }

    private void EndLatest(int version)
    {
        if (version != latestVersion)
            return;

        StopLatestTimer();
        Latest = null;
    }

    private static void RunOnUiThread(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
            action();
        else
            Dispatcher.UIThread.Post(action);
    }
}
