// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

public class AutoSaveTests : IDisposable
{
    private const int ProcessId = 4321;

    private readonly TempFolder temp = TempFolder.Create("autosave");
    private readonly FakeTimeProvider time = new();
    private readonly AutoSaveState state = new();
    private readonly Log log;
    private readonly Project project;
    private readonly ProjectSession session;
    private readonly ProjectFile projectFile;
    private readonly UnsavedChanges unsavedChanges;
    private readonly List<string> writtenPaths = [];

    public AutoSaveTests()
    {
        var provider = TestServiceProviderFactory.Create();
        project = provider.GetRequiredService<Project>();
        session = provider.GetRequiredService<ProjectSession>();
        projectFile = provider.GetRequiredService<ProjectFile>();
        unsavedChanges = provider.GetRequiredService<UnsavedChanges>();
        log = new Log(time);
    }

    public void Dispose() => temp.Dispose();

    private string DefaultFolder => temp.PathOf(ProjectCopies.TempFolderName);

    private string ProcessCopy => ProjectCopyNames.CopyOfProcess(DefaultFolder, ProcessId);

    private AutoSave Create() => Create(temp.Path);

    private AutoSave Create(string tempFolder) => new(session, projectFile, state, log, time, new ProjectCopies(session, state,tempFolder), ProcessId, WriteAndRecord);

    private async Task WriteAndRecord(ProjectModel model, string path)
    {
        await session.WriteAsync(model, path);
        writtenPaths.Add(path);
    }

    private int LoggedErrors() => log.All.Where(entry => entry.Level == LogLevel.Error).Sum(entry => entry.Count);

    private void AdvanceMinutes(int minutes)
    {
        time.Now += minutes * 60 * time.TimestampFrequency;
        time.FireDueTimers();
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public async Task TickAsync_AProjectWithNoPath_WritesTheCopyOfTheProcessInANewFolder()
    {
        project.Name.Value = "Show";
        var autoSave = new AutoSave(session, projectFile, state, log, time, new ProjectCopies(session, state,temp.Path), ProcessId);
        Assert.False(Directory.Exists(DefaultFolder));

        await autoSave.TickAsync();

        Assert.Equal("4321_autosave.cmix", Path.GetFileName(Assert.Single(Directory.GetFiles(DefaultFolder))));
        Assert.Equal(ProjectStateHash.Compute(project), ProjectStateHash.Compute(ProjectSerializer.Load(ProcessCopy)));
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public async Task TickAsync_AProjectWithAPath_WritesTheCopyWithItsName()
    {
        projectFile.ProjectPath = temp.PathOf("Show.cmix");

        await Create().TickAsync();

        Assert.Equal(Path.Combine(DefaultFolder, "Show_autosave.cmix"), Assert.Single(writtenPaths));
    }

    [AvaloniaFact]
    public async Task TickAsync_AProjectWithNoUnsavedChange_WritesOnlyAfterAChange()
    {
        var autoSave = Create();
        unsavedChanges.MarkSaved();

        await autoSave.TickAsync();
        await autoSave.TickAsync();
        Assert.Empty(writtenPaths);

        project.Name.Value = "Changed";
        await autoSave.TickAsync();
        Assert.Single(writtenPaths);
    }

    [AvaloniaFact]
    public async Task TickAsync_TheSameProject_WritesOnlyAfterAChange()
    {
        var autoSave = Create();
        await autoSave.TickAsync();

        await autoSave.TickAsync();
        Assert.Single(writtenPaths);

        project.Name.Value = "Changed";
        await autoSave.TickAsync();
        Assert.Equal(2, writtenPaths.Count);
    }

    [AvaloniaFact]
    public async Task TickAsync_ANewProjectPath_WritesTheCopyWithTheNewNameOnce()
    {
        projectFile.ProjectPath = temp.PathOf("Show.cmix");
        var autoSave = Create();
        await autoSave.TickAsync();

        projectFile.ProjectPath = temp.PathOf("Tour.cmix");
        await autoSave.TickAsync();
        await autoSave.TickAsync();

        Assert.Equal(["Show_autosave.cmix", "Tour_autosave.cmix"], writtenPaths.Select(Path.GetFileName));
    }

    [AvaloniaFact]
    public async Task TickAsync_ANewChosenFolder_WritesTheCopyThereOnce()
    {
        var autoSave = Create();
        await autoSave.TickAsync();

        state.Folder = temp.Folder("Chosen");
        await autoSave.TickAsync();
        await autoSave.TickAsync();

        Assert.Equal([ProcessCopy, ProjectCopyNames.CopyOfProcess(state.Folder, ProcessId)], writtenPaths);
    }

    [AvaloniaFact]
    public async Task TickAsync_WhenAutoSaveIsOff_WritesNothing()
    {
        state.IsEnabled = false;

        await Create().TickAsync();

        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public async Task TickAsync_AChosenFolderThatExists_GetsTheCopy()
    {
        state.Folder = temp.Folder("Chosen");

        await Create().TickAsync();

        Assert.True(File.Exists(ProjectCopyNames.CopyOfProcess(state.Folder, ProcessId)));
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public async Task TickAsync_DuringAWrite_DoesNothing()
    {
        var gate = new TaskCompletionSource();
        var writes = 0;
        var autoSave = new AutoSave(session, projectFile, state, log, time, new ProjectCopies(session, state,temp.Path), ProcessId, (_, _) =>
        {
            Interlocked.Increment(ref writes);
            return gate.Task;
        });
        var first = autoSave.TickAsync();
        project.Name.Value = "Changed";

        var second = autoSave.TickAsync();

        Assert.True(second.IsCompletedSuccessfully);
        Assert.False(first.IsCompleted);
        gate.SetResult();
        await first;
        Assert.Equal(1, writes);
        await autoSave.TickAsync();
        Assert.Equal(2, writes);
    }

    [AvaloniaFact]
    public async Task TickAsync_FailuresAroundAWrite_AddOneErrorForEachRowOfFailures()
    {
        // A file is in the place of the temp folder, so the folder of the copies cannot be made.
        var autoSave = Create(temp.File("blocked"));
        var popups = 0;
        log.ErrorOfActionAdded += (_, _) => popups++;

        await autoSave.TickAsync();
        await autoSave.TickAsync();
        Assert.Equal(1, LoggedErrors());
        Assert.Empty(writtenPaths);

        state.Folder = temp.Folder("Good");
        await autoSave.TickAsync();
        Assert.Single(writtenPaths);
        Assert.Equal(1, LoggedErrors());

        state.Folder = "";
        project.Name.Value = "Changed";
        await autoSave.TickAsync();
        await autoSave.TickAsync();
        Assert.Equal(2, LoggedErrors());
        Assert.Single(writtenPaths);
        Assert.Equal(0, popups);
    }

    [AvaloniaFact]
    public async Task Attach_AfterOnePeriod_RunsATick()
    {
        var written = new TaskCompletionSource<string>();
        var autoSave = CreateWithSignal(written);
        autoSave.Attach();
        autoSave.Attach();
        Assert.Equal(1, time.TimerCount);

        AdvanceMinutes(state.Minutes);

        Assert.Equal(ProcessCopy, await written.Task);
        autoSave.Detach();
    }

    [AvaloniaFact]
    public void Attach_TheTimer_RepeatsWithThePeriodOfTheState()
    {
        var recorder = new PeriodRecorder();
        var autoSave = new AutoSave(session, projectFile, state, log, recorder, new ProjectCopies(session, state,temp.Path), ProcessId);

        autoSave.Attach();
        state.Minutes = 5;
        autoSave.Detach();

        Assert.Equal([TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5)], recorder.Periods);
    }

    [AvaloniaFact]
    public async Task Minutes_ChangedWhileAttached_StartsTheTimerWithTheNewPeriod()
    {
        var written = new TaskCompletionSource<string>();
        var autoSave = CreateWithSignal(written);
        autoSave.Attach();
        state.Minutes = 5;
        Assert.Equal(1, time.TimerCount);

        // A tick at the old period writes the copy of the process.
        AdvanceMinutes(2);
        projectFile.ProjectPath = temp.PathOf("Show.cmix");
        AdvanceMinutes(3);

        Assert.Equal("Show_autosave.cmix", Path.GetFileName(await written.Task));
        autoSave.Detach();
    }

    [AvaloniaFact]
    public void Detach_AnAttachedTimer_StopsTheTicks()
    {
        var autoSave = Create();
        autoSave.Attach();

        autoSave.Detach();
        autoSave.Detach();
        state.Minutes = 5;

        Assert.Equal(0, time.TimerCount);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Attach_AChosenFolderThatDoesNotExist_AddsOneWarning(bool isEnabled)
    {
        state.IsEnabled = isEnabled;
        state.Folder = temp.PathOf("Missing");
        var autoSave = Create();

        autoSave.Attach();
        autoSave.Attach();
        await autoSave.FolderCheck;

        var entry = Assert.Single(log.All);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal(1, entry.Count);
        Assert.Equal($"Auto Save: the folder {state.Folder} does not exist. The copies go to the temp folder.", entry.Text);
        autoSave.Detach();
    }

    [AvaloniaFact]
    public async Task Attach_AChosenFolderThatExists_AddsNoWarning()
    {
        state.Folder = temp.Folder("Chosen");
        var autoSave = Create();

        autoSave.Attach();
        await autoSave.FolderCheck;

        Assert.Empty(log.All);
        autoSave.Detach();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Attach_NoChosenFolder_StartsNoCheck(string? folder)
    {
        state.Folder = folder!;
        var autoSave = Create();

        autoSave.Attach();

        Assert.True(autoSave.FolderCheck.IsCompletedSuccessfully);
        Assert.Empty(log.All);
        autoSave.Detach();
    }

    // The check ends on the UI thread, so it cannot end before the test awaits it.
    [AvaloniaFact]
    public async Task Attach_TheLanguageSetDuringTheCheck_GivesTheWarningInThisLanguage()
    {
        state.Folder = temp.PathOf("Missing");
        var autoSave = Create();

        autoSave.Attach();
        Assert.False(autoSave.FolderCheck.IsCompleted);
        await LanguageScope.RunInChineseAsync(() => autoSave.FolderCheck);

        Assert.Equal($"自动保存：文件夹 {state.Folder} 不存在。副本将保存到临时文件夹。", Assert.Single(log.All).Text);
        autoSave.Detach();
    }

    [AvaloniaFact]
    public async Task Detach_DuringTheCheckOfTheFolder_AddsNoWarning()
    {
        state.Folder = temp.PathOf("Missing");
        var autoSave = Create();

        autoSave.Attach();
        autoSave.Detach();
        await autoSave.FolderCheck;

        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public async Task Folder_ChangedDuringTheCheck_AddsNoWarning()
    {
        state.Folder = temp.PathOf("Missing");
        var autoSave = Create();

        autoSave.Attach();
        state.Folder = temp.PathOf("Other");
        await autoSave.FolderCheck;

        Assert.Empty(log.All);
        autoSave.Detach();
    }

    private AutoSave CreateWithSignal(TaskCompletionSource<string> written) =>
        new(session, projectFile, state, log, time, new ProjectCopies(session, state,temp.Path), ProcessId, (_, path) =>
        {
            written.TrySetResult(path);
            return Task.CompletedTask;
        });

    // Keeps the period of each timer.
    private sealed class PeriodRecorder : TimeProvider
    {
        public List<TimeSpan> Periods { get; } = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Periods.Add(period);
            return base.CreateTimer(callback, state, dueTime, period);
        }
    }
}
