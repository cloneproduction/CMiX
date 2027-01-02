// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// An exception that no code catches leaves a line in the crash log and a copy of the project.
// On the UI thread it also goes to the Log, and the dispatcher continues.
public class CrashSaveTests : IDisposable
{
    private const int ProcessId = 4321;

    private readonly TempFolder temp = TempFolder.Create("crash-save");
    private readonly AutoSaveState state = new();
    private readonly FakeTimeProvider time = new();
    private readonly Log log;
    private readonly UnsavedChanges unsavedChanges;
    private readonly Project project;
    private readonly ProjectSession session;
    private readonly ProjectFile projectFile;
    private readonly SettingsFile<ConnectionSettings> settingsFile;
    private readonly SettingsSave settingsSave;

    public CrashSaveTests()
    {
        var provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<TimeProvider>(time);
            services.AddSingleton<IDialogService>(_ => new DialogService(new ThrowingDialogManager()));
        });
        log = provider.GetRequiredService<Log>();
        unsavedChanges = provider.GetRequiredService<UnsavedChanges>();
        project = provider.GetRequiredService<Project>();
        session = provider.GetRequiredService<ProjectSession>();
        projectFile = provider.GetRequiredService<ProjectFile>();
        settingsFile = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
        settingsSave = provider.GetRequiredService<SettingsSave>();
    }

    public void Dispose()
    {
        TestServiceProviderFactory.RemoveSettingsFolderOf(settingsFile);
        temp.Dispose();
    }

    private string DefaultFolder => temp.PathOf(ProjectCopies.TempFolderName);

    private string ProcessCopy => Path.Combine(DefaultFolder, "4321_crash.cmix");

    private CrashSave Create() => Create(temp.Path);

    private CrashSave Create(string tempFolder) =>
        new(project, settingsSave, projectFile, new ProjectCopies(session, state,tempFolder), log, time, ProcessId);

    private CrashSave Install() => Install(temp.Path);

    // The caller disposes it, so no handler stays for the next test.
    // The cleanup removes the errors of the tests before.
    private CrashSave Install(string tempFolder)
    {
        CleanMemory();
        var crashSave = Create(tempFolder);
        crashSave.Install();
        return crashSave;
    }

    // The error leaves a job of the dispatcher, as in the Studio.
    private static void Throw(string message) => Run(() => throw new InvalidOperationException(message));

    // In its own method, so nothing holds the task when the memory is cleaned.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FailInATask(string message) =>
        new Task(() => throw new InvalidOperationException(message)).RunSynchronously(TaskScheduler.Default);

    // .NET reports the error of a task that nobody awaits when it cleans the memory.
    private static void CleanMemory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static void Run(Action action)
    {
        Dispatcher.UIThread.Post(action);
        Dispatcher.UIThread.RunJobs();
    }

    private void MoveTime(TimeSpan duration) => time.Now += (long)(duration.TotalSeconds * time.TimestampFrequency);

    private int CrashLines(string message) =>
        File.ReadLines(Path.Combine(DefaultFolder, CrashSave.LogFileName)).Count(line => line.Contains(message));

    private int CompositionsOfTheCopy() => ProjectSerializer.Load(ProcessCopy).CompositionManager.ManagerData.Items.Count;

    private static void AssertTheDispatcherRuns()
    {
        var hasRun = false;
        Run(() => hasRun = true);
        Assert.True(hasRun);
    }

    // A file dialog that the platform cannot open.
    private sealed class ThrowingDialogManager : MainWindowDialogManager
    {
        public ThrowingDialogManager()
            : base(new EmptyViewLocator(), new DialogFactory())
        {
        }

        public override Task<object?> ShowFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, Func<object, string>? resultToString = null) =>
            Task.FromException<object?>(new InvalidOperationException("no dialog"));
    }

    [AvaloniaFact]
    public void Handle_AnException_WritesTheExceptionToTheLogNextToTheCopy()
    {
        Create().Handle(new InvalidOperationException("the crash of the test"));

        Assert.Contains("the crash of the test", File.ReadAllText(Path.Combine(DefaultFolder, "cmix-crash.txt")));
        Assert.True(File.Exists(ProcessCopy));
    }

    [AvaloniaFact]
    public void Handle_AProjectWithNoPath_WritesTheCopyOfTheProcessInANewFolder()
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        Assert.False(Directory.Exists(DefaultFolder));

        Create().Handle(new InvalidOperationException());

        var saved = ProjectSerializer.Load(ProcessCopy);
        Assert.Single(saved.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Handle_AProjectWithAPath_WritesTheCopyWithItsName()
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        projectFile.ProjectPath = temp.PathOf("Show.cmix");

        Create().Handle(new InvalidOperationException());

        var saved = ProjectSerializer.Load(Path.Combine(DefaultFolder, "Show_crash.cmix"));
        Assert.Single(saved.CompositionManager.ManagerData.Items);
        Assert.False(File.Exists(ProcessCopy));
        Assert.False(File.Exists(projectFile.ProjectPath));
    }

    [AvaloniaFact]
    public void Handle_AChosenFolderThatExists_GetsTheCopyAndTheLog()
    {
        state.Folder = temp.Folder("Chosen");

        Create().Handle(new InvalidOperationException());

        Assert.True(File.Exists(ProjectCopyNames.CrashCopyOf(state.Folder, null, ProcessId)));
        Assert.True(File.Exists(Path.Combine(state.Folder, CrashSave.LogFileName)));
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public void Handle_WhenAutoSaveIsOff_WritesTheCopy()
    {
        state.IsEnabled = false;

        Create().Handle(new InvalidOperationException());

        Assert.True(File.Exists(ProcessCopy));
    }

    [AvaloniaFact]
    public void Handle_AChangeOfTheSettings_SavesIt()
    {
        settingsFile.Change(settings => settings.Redis.Ip = "10.0.0.6");

        Create().Handle(new InvalidOperationException());

        Assert.Equal("10.0.0.6", new SettingsFile<ConnectionSettings>(settingsFile.FilePath).Load().Redis.Ip);
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public void Handle_ASecondCrashAfterAFailedWrite_SavesTheSettings()
    {
        var crashSave = Create();
        settingsFile.Change(settings => settings.Redis.Ip = "10.0.0.6");
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile.FilePath)!);

        // A lock on the temporary file stands for a disk that refuses the write.
        using (File.Open(settingsFile.FilePath + ".tmp", FileMode.OpenOrCreate, FileAccess.Read, FileShare.None))
            crashSave.Handle(new InvalidOperationException());

        Assert.False(File.Exists(settingsFile.FilePath));
        Assert.StartsWith(ConnectionSettings.FileName + " is not saved: ", Assert.Single(log.All).Text);

        crashSave.Handle(new InvalidOperationException());

        Assert.Equal("10.0.0.6", new SettingsFile<ConnectionSettings>(settingsFile.FilePath).Load().Redis.Ip);
    }

    [AvaloniaFact]
    public void Handle_CalledTwice_KeepsBothLinesAndTheLastProject()
    {
        var crashSave = Create();
        crashSave.Handle(new InvalidOperationException("the first crash"));
        project.CompositionManager.Edits.AddItem(typeof(Composition));

        crashSave.Handle(new InvalidOperationException("the second crash"));

        var text = File.ReadAllText(Path.Combine(DefaultFolder, CrashSave.LogFileName));
        Assert.Contains("the first crash", text);
        Assert.Contains("the second crash", text);
        Assert.Single(ProjectSerializer.Load(ProcessCopy).CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Handle_AFolderThatCannotBeMade_DoesNotThrowAndWritesTheCopyLater()
    {
        // A file is in the place of the temp folder, so the folder of the copies cannot be made.
        var crashSave = Create(temp.File("blocked"));

        crashSave.Handle(new InvalidOperationException());
        crashSave.Handle(new InvalidOperationException());
        Assert.False(Directory.Exists(temp.PathOf("blocked")));

        state.Folder = temp.Folder("Good");
        crashSave.Handle(new InvalidOperationException());
        Assert.True(File.Exists(ProjectCopyNames.CrashCopyOf(state.Folder, null, ProcessId)));
    }

    [AvaloniaFact]
    public void Install_TwoErrorsWithinTheInterval_GiveOneCopyAndOneEntryWithTheCountTwo()
    {
        using var crashSave = Install();
        Throw("the error of a timer");
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        MoveTime(CrashSave.SaveInterval - TimeSpan.FromSeconds(1));

        Throw("the error of a timer");

        var entry = Assert.Single(log.All);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("Unexpected error: the error of a timer", entry.Text);
        Assert.Equal(2, entry.Count);
        Assert.Equal(1, CrashLines("the error of a timer"));
        Assert.Equal(0, CompositionsOfTheCopy());
    }

    [AvaloniaFact]
    public void Install_AnErrorAfterTheInterval_WritesANewCopy()
    {
        using var crashSave = Install();
        Throw("the first error");
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        MoveTime(CrashSave.SaveInterval);

        Throw("the second error");

        Assert.Equal(1, CrashLines("the first error"));
        Assert.Equal(1, CrashLines("the second error"));
        Assert.Equal(1, CompositionsOfTheCopy());
    }

    [AvaloniaFact]
    public void Install_TwoErrorsAndAMemoryCleanupAfterEach_WriteOneLineAndOneCopy()
    {
        using var crashSave = Install();
        Throw("the first error");
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        CleanMemory();
        Assert.Equal(1, CrashLines("the first error"));

        Throw("the second error");
        CleanMemory();

        Assert.Equal(1, CrashLines("the first error"));
        Assert.Equal(0, CrashLines("the second error"));
        Assert.Equal(0, CompositionsOfTheCopy());
    }

    [AvaloniaFact]
    public void Install_AnErrorThatHoldsAnotherErrorAndAMemoryCleanup_WritesNoNewCopy()
    {
        using var crashSave = Install();
        Run(() => throw new AggregateException(new InvalidOperationException("the error of a wait")));
        project.CompositionManager.Edits.AddItem(typeof(Composition));

        CleanMemory();

        Assert.Equal(0, CompositionsOfTheCopy());
    }

    [AvaloniaFact]
    public void Install_TwoTasksThatFailAndThatNobodyAwaits_AreInTheCrashLog()
    {
        using var crashSave = Install();

        for (var call = 1; call <= 2; call++)
        {
            FailInATask($"the error of task {call}");
            CleanMemory();

            Assert.NotEqual(0, CrashLines($"the error of task {call}"));
        }
    }

    [AvaloniaFact]
    public void Install_TwoTasksThatFail_ReadTheProjectOnTheUiThread()
    {
        using var crashSave = Install();

        for (var call = 1; call <= 2; call++)
        {
            FailInATask($"the error of task {call}");
            CleanMemory();
            Assert.False(File.Exists(ProcessCopy));

            project.CompositionManager.Edits.AddItem(typeof(Composition));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(call, CompositionsOfTheCopy());
            File.Delete(ProcessCopy);
            MoveTime(CrashSave.SaveInterval);
        }
    }

    [AvaloniaFact]
    public void Install_TwoTasksThatFailWithinTheInterval_GiveTwoLinesAndOneCopy()
    {
        using var crashSave = Install();

        for (var call = 1; call <= 2; call++)
        {
            FailInATask($"the error of task {call}");
            CleanMemory();
            Dispatcher.UIThread.RunJobs();
            project.CompositionManager.Edits.AddItem(typeof(Composition));
        }

        Assert.NotEqual(0, CrashLines("the error of task 1"));
        Assert.NotEqual(0, CrashLines("the error of task 2"));
        Assert.Equal(0, CompositionsOfTheCopy());
    }

    [AvaloniaFact]
    public void Install_ADialogThatThrowsInOpenProjectTwice_LogsTheErrorAndLeavesTheCommandOn()
    {
        using var crashSave = Install();
        unsavedChanges.MarkSaved();
        var command = projectFile.OpenProjectCommand;

        for (var call = 1; call <= 2; call++)
        {
            Run(() => command.Execute(null));

            var entry = Assert.Single(log.All);
            Assert.Equal("Unexpected error: no dialog", entry.Text);
            Assert.Equal(call, entry.Count);
            Assert.True(command.CanExecute(null));
            AssertTheDispatcherRuns();
        }
    }

    [AvaloniaFact]
    public void Install_ALogAndAFolderThatFail_KeepTheDispatcherRunning()
    {
        // A file is in the place of the temp folder, so the folder of the copies cannot be made.
        using var crashSave = Install(temp.File("blocked"));
        log.PropertyChanged += (_, _) => throw new InvalidOperationException("the footer");

        for (var call = 1; call <= 2; call++)
        {
            Throw($"error {call}");
            MoveTime(CrashSave.SaveInterval);
            AssertTheDispatcherRuns();
        }
    }

    [AvaloniaFact]
    public void Dispose_AfterInstall_LeavesTheErrorToTheDispatcher()
    {
        Install().Dispose();

        Assert.Throws<InvalidOperationException>(() => Throw("the error after the end"));

        Assert.Empty(log.All);
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public void CrashSave_FromTheContainer_IsBuiltWithTheLoadedState()
    {
        var chosen = temp.Folder("Chosen");
        var provider = TestServiceProviderFactory.Create();
        var file = provider.GetRequiredService<SettingsFile<PreferencesSettings>>();
        file.Save(new PreferencesSettings { AutoSave = new AutoSaveSettings { Folder = chosen } });

        Assert.NotNull(provider.GetRequiredService<CrashSave>());
        Assert.Equal(chosen, provider.GetRequiredService<AutoSaveState>().Folder);

        TestServiceProviderFactory.RemoveSettingsFolderOf(file);
    }
}
