// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

public class LogTests
{
    private readonly FakeTimeProvider time = new();

    [AvaloniaFact]
    public void Services_TwoRequests_GiveTheSameLog()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<Log>(), provider.GetRequiredService<Log>());
    }

    [AvaloniaFact]
    public void Add_ThreeEntries_ShowsTheNewest()
    {
        var log = new Log(time);

        log.Info("one");
        log.Warning("two");
        log.Error("three");

        Assert.Equal("three", log.Latest?.Text);
        Assert.Equal(LogLevel.Error, log.Latest?.Level);
    }

    [AvaloniaFact]
    public void Add_TheSameLevelAndText_CountsTheNewest()
    {
        var log = new Log(time);

        log.Error("failed");
        var entry = log.Latest;
        log.Error("failed");
        log.Error("failed");

        Assert.Same(entry, log.Latest);
        Assert.Equal(3, entry?.Count);
    }

    [AvaloniaFact]
    public void Add_TheSameTextAtAnotherLevel_ReplacesTheLatest()
    {
        var log = new Log(time);

        log.Warning("failed");
        log.Error("failed");

        Assert.Equal(LogLevel.Error, log.Latest?.Level);
        Assert.Equal(1, log.Latest?.Count);
    }

    [AvaloniaFact]
    public void Info_AfterTheDuration_LeavesTheFooter()
    {
        var log = new Log(time);

        log.Info("saved");
        Pass(Log.LatestDuration.TotalSeconds - 1);
        Assert.NotNull(log.Latest);

        Pass(1);

        Assert.Null(log.Latest);
    }

    [AvaloniaFact]
    public void Warning_ARepeatBeforeTheDuration_StartsTheDurationAgain()
    {
        var log = new Log(time);

        log.Warning("blocked");
        Pass(Log.LatestDuration.TotalSeconds - 1);
        log.Warning("blocked");
        Pass(Log.LatestDuration.TotalSeconds - 1);
        Assert.NotNull(log.Latest);

        Pass(1);

        Assert.Null(log.Latest);
    }

    [AvaloniaFact]
    public void Error_AfterTheErrorDuration_LeavesTheFooter()
    {
        var log = new Log(time);

        log.Info("saved");
        log.Error("failed");
        Pass(Log.LatestErrorDuration.TotalSeconds);

        Assert.Null(log.Latest);
    }

    [AvaloniaFact]
    public void Error_BeforeTheErrorDuration_Stays()
    {
        var log = new Log(time);

        log.Error("failed");
        Pass(Log.LatestErrorDuration.TotalSeconds - 1);

        Assert.Equal("failed", log.Latest?.Text);
    }

    [AvaloniaFact]
    public void Error_ANewEntry_ReplacesIt()
    {
        var log = new Log(time);

        log.Error("failed");
        log.Info("saved");

        Assert.Equal("saved", log.Latest?.Text);
        Pass(Log.LatestDuration.TotalSeconds);
        Assert.Null(log.Latest);
    }

    [AvaloniaFact]
    public void Error_FromAWorkerThread_AddsOnTheUiThread()
    {
        var log = new Log(time);

        // A thread of its own: Task.Wait can run the task inline on the UI thread.
        var worker = new Thread(() => log.Error("failed"));
        worker.Start();
        worker.Join();
        Assert.Null(log.Latest);

        Dispatcher.UIThread.RunJobs();

        Assert.Equal("failed", log.Latest?.Text);
    }

    [AvaloniaFact]
    public void ErrorOfAction_AText_AddsAnErrorAndRaisesTheEvent()
    {
        var log = new Log(time);
        var raised = new List<LogEntry>();
        log.ErrorOfActionAdded += (_, entry) => raised.Add(entry);

        log.ErrorOfAction("failed");
        log.ErrorOfAction("failed");

        var entry = Assert.Single(log.All);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal(2, entry.Count);
        Assert.Equal([entry, entry], raised);
    }

    [AvaloniaFact]
    public void Error_AText_RaisesNoEvent()
    {
        var log = new Log(time);
        var raised = 0;
        log.ErrorOfActionAdded += (_, _) => raised++;

        log.Error("failed");

        Assert.Equal("failed", log.Latest?.Text);
        Assert.Equal(0, raised);
    }

    [AvaloniaFact]
    public void ErrorOfAction_FromAWorkerThread_RaisesTheEventOnTheUiThread()
    {
        var log = new Log(time);
        var raisedOnUiThread = new List<bool>();
        log.ErrorOfActionAdded += (_, _) => raisedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

        // A thread of its own: Task.Wait can run the task inline on the UI thread.
        var worker = new Thread(() => log.ErrorOfAction("failed"));
        worker.Start();
        worker.Join();
        Assert.Empty(raisedOnUiThread);

        Dispatcher.UIThread.RunJobs();

        Assert.Equal([true], raisedOnUiThread);
        Assert.Equal("failed", log.Latest?.Text);
    }

    [AvaloniaFact]
    public void Add_ThreeEntries_KeepsThemInOrder()
    {
        var log = new Log(time);

        log.Info("one");
        log.Warning("two");
        log.Error("three");

        Assert.Equal(["one", "two", "three"], log.All.Select(entry => entry.Text));
        Assert.Same(log.Latest, log.All[^1]);
    }

    [AvaloniaFact]
    public void Add_TheSameLevelAndText_CountsOneEntry()
    {
        var log = new Log(time);

        log.Error("failed");
        log.Error("failed");
        log.Error("failed");

        var entry = Assert.Single(log.All);
        Assert.Equal(3, entry.Count);
    }

    [AvaloniaFact]
    public void Add_MoreThanTheLimit_DropsTheOldest()
    {
        var log = new Log(time);

        for (var index = 0; index <= Log.AllLimit; index++)
            log.Info($"entry {index}");

        Assert.Equal(Log.AllLimit, log.All.Count);
        Assert.Equal("entry 1", log.All[0].Text);
        Assert.Equal($"entry {Log.AllLimit}", log.All[^1].Text);
    }

    [AvaloniaFact]
    public void End_TheLatest_KeepsItInAll()
    {
        var log = new Log(time);

        log.Info("saved");
        Pass(Log.LatestDuration.TotalSeconds);
        Assert.Null(log.Latest);

        log.Info("saved");

        Assert.Equal(2, log.All.Count);
        Assert.Equal(1, log.All[1].Count);
        Assert.Same(log.Latest, log.All[1]);
    }

    private void Pass(double seconds)
    {
        time.Now += (long)(seconds * time.TimestampFrequency);
        time.FireDueTimers();
        Dispatcher.UIThread.RunJobs();
    }
}
