// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// A file that opens while the Studio and the engine share one store.
public class ProjectFileTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly InMemorySyncStore store = new();
    private readonly List<SyncPeer> peers = [];

    public void Dispose()
    {
        foreach (var peer in peers)
            peer.Dispose();
        windows.Dispose();
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhenTheLoadFails_PushesTheEmptyProjectAndLogsTheError()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(services => services.AddSingleton<ISyncTarget, FailingLoadTarget>());
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        Assert.Equal(4, await CompositionsIn(store));
        var log = provider.GetRequiredService<Log>();
        var raised = new List<LogEntry>();
        log.ErrorOfActionAdded += (_, added) => raised.Add(added);

        await viewModel.ProjectFile.OpenProjectFromPath(path);

        Assert.Equal(0, await CompositionsIn(store));
        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(entry, Assert.Single(raised));
        Assert.EndsWith("The apply failed.", entry.Text);
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhenTheLoadFailsInAnOutage_EmptiesTheEngineAfterTheReconnect()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(services => services.AddSingleton<ISyncTarget, FailingLoadTarget>());
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        var engine = StartEngine();
        await WaitUntil(() => CompositionsOf(engine) == 4);

        store.SimulateDisconnect("The server is down.");
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        store.SimulateReconnect();

        await WaitUntil(() => CompositionsOf(engine) == 0);
        Assert.Equal(0, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhileThePeerIsNotJoined_SendsNothing()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        AddFourCompositions(viewModel);
        // An entry that the Studio does not have keeps its peer out of sync.
        await store.ConnectAsync(CancellationToken.None);
        await store.AppendAsync([0]);
        var peer = StartStudio(provider);
        await WaitUntil(() => peer.Phase == SyncPhase.NotInSync);

        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();

        Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.False(peer.IsJoined);
        Assert.Equal(0, peer.PendingMessages);
        Assert.Single(store.Entries);
    }

    [AvaloniaFact]
    public async Task SaveProject_AfterAFailedSave_ReplacesTheErrorWithTheInfo()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var badPath = temp.PathOf(Path.Combine("missing", "project.cmix"));
        var (provider, _, viewModel) = windows.ShowMainWindow(services =>
            services.AddSingleton<IDialogService>(_ => new DialogService(new FakeFileDialogManager(badPath))));
        var log = provider.GetRequiredService<Log>();
        var raised = new List<LogEntry>();
        log.ErrorOfActionAdded += (_, added) => raised.Add(added);
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        await ((IAsyncRelayCommand)viewModel.ProjectFile.SaveAsProjectCommand).ExecuteAsync(null);
        Assert.Equal(LogLevel.Error, log.Latest?.Level);
        Assert.Same(log.Latest, Assert.Single(raised));

        await ((IAsyncRelayCommand)viewModel.ProjectFile.SaveProjectCommand).ExecuteAsync(null);

        var entry = Assert.IsType<LogEntry>(log.Latest);
        Assert.Equal(LogLevel.Info, entry.Level);
        Assert.Equal("Saved project.cmix", entry.Text);
    }

    [AvaloniaFact]
    public async Task RecoverProjectFromPath_AGoodCopy_LoadsItWithNoPathAndAsUnsaved()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        AddFourCompositions(viewModel);

        await viewModel.ProjectFile.RecoverProjectFromPath(path);

        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.Equal("(Unsaved)", viewModel.ProjectFile.TitleBarText);
        Assert.True(viewModel.ProjectFile.HasUnsavedChanges);
        Assert.Equal("Recovered project.cmix", provider.GetRequiredService<Log>().Latest?.Text);
    }

    [AvaloniaFact]
    public async Task RecoverProjectFromPath_WhileThePeerIsJoined_PushesTheProject()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        Assert.Equal(4, await CompositionsIn(store));

        await viewModel.ProjectFile.RecoverProjectFromPath(path);

        Assert.Equal(1, await CompositionsIn(store));
    }

    [AvaloniaFact]
    public async Task RecoverProjectFromPath_WhenTheLoadFails_LeavesTheEmptyProjectAndLogsTheError()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(services => services.AddSingleton<ISyncTarget, FailingLoadTarget>());
        AddFourCompositions(viewModel);

        await viewModel.ProjectFile.RecoverProjectFromPath(path);

        Assert.Equal(0, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
        Assert.Equal("Recover: project.cmix: The apply failed.", provider.GetRequiredService<Log>().Latest?.Text);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhenTheLoadFailsInChinese_LogsTheActionTheFileAndTheError()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(services => services.AddSingleton<ISyncTarget, FailingLoadTarget>());

        await LanguageScope.RunInChineseAsync(() => viewModel.ProjectFile.OpenProjectFromPath(path));

        Assert.Equal("打开项目：project.cmix：The apply failed.", provider.GetRequiredService<Log>().Latest?.Text);
    }

    [AvaloniaFact]
    public async Task SaveProject_InChinese_LogsTheSavedFileThenTheFailure()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var badPath = temp.PathOf(Path.Combine("missing", "bad.cmix"));
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(badPath));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        var log = provider.GetRequiredService<Log>();

        await LanguageScope.RunInChineseAsync(async () =>
        {
            await viewModel.ProjectFile.SaveProjectCommand.ExecuteAsync(null);
            Assert.Equal("已保存 project.cmix", log.Latest?.Text);

            await viewModel.ProjectFile.SaveAsProjectCommand.ExecuteAsync(null);
            Assert.StartsWith("保存项目：bad.cmix：", log.Latest?.Text);
        });
    }

    [AvaloniaFact]
    public async Task RecoverProjectFromPath_ABrokenFileTwoTimes_KeepsTheProjectAndThePathBothTimes()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var broken = temp.File("broken.cmix", "not a project");
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        var raised = new List<LogEntry>();
        provider.GetRequiredService<Log>().ErrorOfActionAdded += (_, added) => raised.Add(added);

        for (var call = 1; call <= 2; call++)
        {
            await viewModel.ProjectFile.RecoverProjectFromPath(broken);

            Assert.Equal(call, raised.Count);
            Assert.StartsWith("Recover: broken.cmix: ", raised[^1].Text);
            Assert.Equal(1, CompositionsOf(viewModel.Project));
            Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
            Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
        }
    }

    [AvaloniaFact]
    public async Task OpenProjectCommand_InChinese_NamesTheFileTypeInChinese()
    {
        using var temp = TempFolder.Create("projectfile");
        var dialogs = new FakeFileDialogManager(null);
        var (_, viewModel) = ShowStudioWithCopies(temp, dialogs);

        await LanguageScope.RunInChineseAsync(() => viewModel.ProjectFile.OpenProjectCommand.ExecuteAsync(null));
        Assert.Equal("CMiX 项目", Assert.Single(dialogs.LastOpenSettings!.Filters).Name);

        await viewModel.ProjectFile.OpenProjectCommand.ExecuteAsync(null);
        Assert.Equal("CMiX Project", Assert.Single(dialogs.LastOpenSettings!.Filters).Name);
    }

    [AvaloniaFact]
    public async Task Replaced_OfAnOpenAndARecover_ComesAfterTheStateAndBeforeThePush()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        var states = new List<(string? Path, bool IsUnsaved, int InProject, int InStore)>();
        projectFile.Replaced += () => states.Add(
            (projectFile.ProjectPath, projectFile.HasUnsavedChanges, CompositionsOf(viewModel.Project), CompositionsIn(store).Result));

        await projectFile.OpenProjectFromPath(path);
        Assert.Equal((path, false, 1, 4), Assert.Single(states));
        Assert.Equal(1, await CompositionsIn(store));

        await projectFile.RecoverProjectFromPath(path);
        Assert.Equal((null, true, 1, 1), states[1]);
        Assert.Equal(2, states.Count);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhenAHandlerOfReplacedThrows_PushesTheProject()
    {
        await AssertPushesWhenAHandlerThrows(projectFile =>
            projectFile.Replaced += () => throw new InvalidOperationException("The handler failed."));
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_WhenAHandlerOfProjectPathThrows_PushesTheProject()
    {
        await AssertPushesWhenAHandlerThrows(projectFile => projectFile.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ProjectFile.ProjectPath) && projectFile.ProjectPath is not null)
                throw new InvalidOperationException("The handler failed.");
        });
    }

    private async Task AssertPushesWhenAHandlerThrows(Action<ProjectFile> attach)
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        attach(viewModel.ProjectFile);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.ProjectFile.OpenProjectFromPath(path));

        Assert.Equal("The handler failed.", failure.Message);
        Assert.Equal(1, await CompositionsIn(store));
    }

    // The end of a read comes back through the UI thread, so a New in the same turn runs during the read.
    [AvaloniaFact]
    public async Task OpenProjectFromPath_ANewDuringTheRead_DropsTheSlowProject()
    {
        using var temp = TempFolder.Create("projectfile");
        var slow = WriteProject(temp);
        var next = temp.PathOf("next.cmix");
        ProjectFixtures.WriteProjectWithThreeCompositions(next);
        var (provider, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        AddFourCompositions(viewModel);
        await StartAndJoinStudio(provider);
        var replaced = new List<int>();
        projectFile.Replaced += () => replaced.Add(CompositionsOf(viewModel.Project));

        foreach (var open in new[] { projectFile.OpenProjectFromPath, (Func<string, Task>)projectFile.RecoverProjectFromPath })
        {
            var slowOpen = open(slow);
            await projectFile.NewProjectCommand.ExecuteAsync(null);
            await slowOpen;

            Assert.Equal([0], replaced);
            Assert.Equal(0, CompositionsOf(viewModel.Project));
            Assert.Null(projectFile.ProjectPath);
            Assert.False(projectFile.HasUnsavedChanges);
            Assert.NotEqual(1, await CompositionsIn(store));
            replaced.Clear();
        }

        var lastSlowOpen = projectFile.OpenProjectFromPath(slow);
        await projectFile.NewProjectCommand.ExecuteAsync(null);
        await projectFile.OpenProjectFromPath(next);
        await lastSlowOpen;

        Assert.Equal([0, 3], replaced);
        Assert.Equal(3, CompositionsOf(viewModel.Project));
        Assert.Equal(next, projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
        Assert.Equal(3, await CompositionsIn(store));
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_ASecondOpenAndTheFirstReadEndsFirst_OpensOnlyTheSecond()
    {
        using var temp = TempFolder.Create("projectfile");
        var (first, second) = WriteTwoProjects(temp);
        var (_, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        var replaced = new List<string?>();
        projectFile.Replaced += () => replaced.Add(projectFile.ProjectPath);
        var (firstRead, secondRead) = (new HeldRead(), new HeldRead());
        var firstOpen = firstRead.Start(() => projectFile.OpenProjectFromPath(first));
        var secondOpen = secondRead.Start(() => projectFile.OpenProjectFromPath(second));

        firstRead.End();
        await firstOpen;
        Assert.Empty(replaced);
        Assert.Equal(0, CompositionsOf(viewModel.Project));

        secondRead.End();
        await secondOpen;
        Assert.Equal([second], replaced);
        Assert.Equal(3, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_ASecondOpenAndItsReadEndsFirst_DropsTheFirst()
    {
        using var temp = TempFolder.Create("projectfile");
        var (first, second) = WriteTwoProjects(temp);
        var (_, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        var replaced = new List<string?>();
        projectFile.Replaced += () => replaced.Add(projectFile.ProjectPath);
        var firstRead = new HeldRead();
        var firstOpen = firstRead.Start(() => projectFile.OpenProjectFromPath(first));

        await projectFile.OpenProjectFromPath(second);
        Assert.Equal([second], replaced);

        firstRead.End();
        await firstOpen;
        Assert.Equal([second], replaced);
        Assert.Equal(second, projectFile.ProjectPath);
        Assert.Equal(3, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_ABrokenFileDuringASlowRead_LogsTheErrorAndKeepsTheLoadedProject()
    {
        using var temp = TempFolder.Create("projectfile");
        var (slow, loaded) = WriteTwoProjects(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        await projectFile.OpenProjectFromPath(loaded);
        var slowRead = new HeldRead();
        var slowOpen = slowRead.Start(() => projectFile.OpenProjectFromPath(slow));

        await projectFile.OpenProjectFromPath(temp.File("broken.cmix", "not a project"));
        slowRead.End();
        await slowOpen;

        Assert.StartsWith("Open Project: broken.cmix: ", provider.GetRequiredService<Log>().Latest?.Text);
        Assert.Equal(loaded, projectFile.ProjectPath);
        Assert.Equal(3, CompositionsOf(viewModel.Project));
        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task SaveProject_ABrokenFileOpenedDuringTheSave_MarksTheProjectAsSaved()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var (provider, viewModel) = ShowStudio(_ => { });
        var projectFile = viewModel.ProjectFile;
        await projectFile.OpenProjectFromPath(path);
        AddFourCompositions(viewModel);
        Assert.True(projectFile.HasUnsavedChanges);
        var held = new TaskCompletionSource<byte[]?>();
        provider.GetRequiredService<FakeOutputPicture>().HeldPicture = held;
        var save = projectFile.SaveProjectCommand.ExecuteAsync(null);

        await projectFile.OpenProjectFromPath(temp.File("broken.cmix", "not a project"));
        Assert.False(save.IsCompleted);
        held.SetResult(null);
        await save;

        Assert.False(projectFile.HasUnsavedChanges);
        Assert.Equal(path, projectFile.ProjectPath);
    }

    [AvaloniaFact]
    public async Task Replaced_OfASaveAndASaveAs_IsNotRaised()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var copy = temp.PathOf("copy.cmix");
        var (_, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(copy));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        var raised = 0;
        viewModel.ProjectFile.Replaced += () => raised++;

        await viewModel.ProjectFile.SaveProjectCommand.ExecuteAsync(null);
        await viewModel.ProjectFile.SaveAsProjectCommand.ExecuteAsync(null);

        Assert.Equal(copy, viewModel.ProjectFile.ProjectPath);
        Assert.Equal(0, raised);
    }

    // The folder of the copies is the temp folder of the test.
    private (IServiceProvider Provider, Main ViewModel) ShowStudioWithCopies(TempFolder temp, FakeFileDialogManager dialogs) =>
        ShowStudio(services =>
        {
            services.AddSingleton(_ => new AutoSaveState { Folder = temp.Path });
            services.AddSingleton<IDialogService>(_ => new DialogService(dialogs));
        });

    private static string WriteProject(TempFolder temp)
    {
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        return path;
    }

    // The first has one composition, the second has three.
    private static (string First, string Second) WriteTwoProjects(TempFolder temp)
    {
        var second = temp.PathOf("second.cmix");
        ProjectFixtures.WriteProjectWithThreeCompositions(second);
        return (WriteProject(temp), second);
    }

    private (IServiceProvider Provider, Main ViewModel) ShowStudio(Action<IServiceCollection> replace)
    {
        var (provider, _, viewModel) = windows.ShowMainWindow(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store);
            replace(services);
        });
        return (provider, viewModel);
    }

    private static void AddFourCompositions(Main viewModel)
    {
        for (var i = 0; i < 4; i++)
            viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
    }

    private async Task StartAndJoinStudio(IServiceProvider provider)
    {
        var peer = StartStudio(provider);
        await WaitUntil(() => peer.IsJoined);
    }

    private SyncPeer StartStudio(IServiceProvider provider)
    {
        var peer = provider.GetRequiredService<SyncPeer>();
        peers.Add(peer);
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), SyncOptions.Defaults);
        return peer;
    }

    private Project StartEngine()
    {
        var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store));
        var project = provider.GetRequiredService<Project>();
        var peer = provider.GetRequiredService<SyncPeer>();
        peers.Add(peer);
        peer.SetDispatcher(action => Dispatcher.UIThread.Post(action));
        peer.StartAsEngineInline(SyncOptions.Defaults);
        return project;
    }

    private static int CompositionsOf(Project project) => project.CompositionManager.ManagerData.Items.Count;

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }

    private static async Task<int> CompositionsIn(InMemorySyncStore store)
    {
        var snapshot = await store.ReadSnapshotAsync();
        var model = (ProjectModel)MessagePackSerialization.Deserialize<IControlModel>(new ReadOnlyMemory<byte>(snapshot.Model));
        return model.CompositionManager.ManagerData.Items.Count();
    }

    // An open whose read ends only when the test says so: what comes after the read waits for End.
    private sealed class HeldRead : SynchronizationContext
    {
        private readonly SynchronizationContext _uiThread = Current!;
        private readonly TaskCompletionSource _end = new();

        public Task Start(Func<Task> open)
        {
            SetSynchronizationContext(this);
            try
            {
                return open();
            }
            finally
            {
                SetSynchronizationContext(_uiThread);
            }
        }

        public void End() => _end.SetResult();

        public override void Post(SendOrPostCallback callback, object? state) =>
            _end.Task.ContinueWith(_ => _uiThread.Post(callback, state), TaskScheduler.Default);
    }

    // A sync target that fails in the middle of a load.
    private sealed class FailingLoadTarget : ISyncTarget
    {
        private readonly Project _project;

        public FailingLoadTarget(Project project) => _project = project;

        public IControlModel Capture() => _project.ToModel();

        public void ApplySnapshot(IControlModel model)
        {
            _project.ApplySnapshot((ProjectModel)model);
            throw new InvalidOperationException("The apply failed.");
        }

        public void Apply(IMessage message)
        {
        }

        public bool AreSame(IControlModel local, IControlModel stored) => false;
    }

    [AvaloniaFact]
    public void ClearPath_OfASavedProject_GivesNoPathAndUnsavedChanges()
    {
        var provider = TestServiceProviderFactory.Create();
        var projectFile = provider.GetRequiredService<ProjectFile>();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        projectFile.ProjectPath = @"C:\shows\Old.cmix";

        projectFile.ClearPath();

        Assert.Null(projectFile.ProjectPath);
        Assert.True(projectFile.HasUnsavedChanges);
        Assert.Equal("(Unsaved)", projectFile.TitleBarText);
    }
}
