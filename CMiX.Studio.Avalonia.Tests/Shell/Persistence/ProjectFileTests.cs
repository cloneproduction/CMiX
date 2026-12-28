// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Status;
using CMiX.Foundation.Networking.Store;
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
    public async Task RecoverAutoSaveCommand_WithUnsavedChangesAndCancel_LoadsNothing()
    {
        using var temp = TempFolder.Create("projectfile");
        var dialogs = new FakeFileDialogManager(WriteProject(temp));
        var (provider, viewModel) = ShowStudioWithCopies(temp, dialogs);
        AddFourCompositions(viewModel);

        await viewModel.ProjectFile.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(1, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Equal(0, dialogs.TimesShown);
        Assert.Equal(4, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_AChosenCopy_OpensTheDialogOnTheCopiesAndRecoversIt()
    {
        using var temp = TempFolder.Create("projectfile");
        var dialogs = new FakeFileDialogManager(WriteProject(temp));
        var (_, viewModel) = ShowStudioWithCopies(temp, dialogs);

        await viewModel.ProjectFile.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(temp.Path, dialogs.LastOpenSettings?.SuggestedStartLocation?.LocalPath);
        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.True(viewModel.ProjectFile.HasUnsavedChanges);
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
    public async Task RecoverAutoSaveCommand_ACancelledDialog_ChangesNothing()
    {
        using var temp = TempFolder.Create("projectfile");
        var path = WriteProject(temp);
        var dialogs = new FakeFileDialogManager(null);
        var (_, viewModel) = ShowStudioWithCopies(temp, dialogs);
        await viewModel.ProjectFile.OpenProjectFromPath(path);

        await viewModel.ProjectFile.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.TimesShown);
        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_WithNoFolderOfCopies_OpensTheDialogWithNoStartLocation()
    {
        using var temp = TempFolder.Create("projectfile");
        var dialogs = new FakeFileDialogManager(null);
        var (provider, _) = ShowStudioWithCopies(temp, dialogs);

        await ProjectFileWithTempFolder(provider, temp.Path).RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.NotNull(dialogs.LastOpenSettings);
        Assert.Null(dialogs.LastOpenSettings.SuggestedStartLocation);
    }

    [AvaloniaFact]
    public async Task RecoverLastSessionCommand_WithNoQuitFileTwoTimes_AddsTheInfoAndChangesNothing()
    {
        using var temp = TempFolder.Create("projectfile");
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        AddFourCompositions(viewModel);

        for (var call = 1; call <= 2; call++)
        {
            await viewModel.ProjectFile.RecoverLastSessionCommand.ExecuteAsync(null);

            // The log counts an equal entry and does not add it again.
            var entry = Assert.IsType<LogEntry>(provider.GetRequiredService<Log>().Latest);
            Assert.Equal(LogLevel.Info, entry.Level);
            Assert.Equal("No last session to recover", entry.Text);
            Assert.Equal(call, entry.Count);
            Assert.Equal(4, CompositionsOf(viewModel.Project));
        }
        Assert.Equal(0, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
    }

    [AvaloniaFact]
    public async Task RecoverLastSessionCommand_WithUnsavedChangesAndCancel_LoadsNothing()
    {
        using var temp = TempFolder.Create("projectfile");
        File.Move(WriteProject(temp), AutoSaveFolder.QuitFile(temp.Path));
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        AddFourCompositions(viewModel);

        await viewModel.ProjectFile.RecoverLastSessionCommand.ExecuteAsync(null);

        Assert.Equal(1, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Equal(4, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task WriteLastSession_ThenRecoverLastSessionCommand_LoadsTheProjectWithNoPathAndAsUnsaved()
    {
        using var temp = TempFolder.Create("projectfile");
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        AddFourCompositions(viewModel);

        viewModel.ProjectFile.WriteLastSession();

        Assert.True(File.Exists(temp.PathOf("quit.cmix")));
        await viewModel.ProjectFile.NewProjectCommand.ExecuteAsync(null);
        Assert.Equal(0, CompositionsOf(viewModel.Project));

        await viewModel.ProjectFile.RecoverLastSessionCommand.ExecuteAsync(null);

        Assert.Equal(4, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.True(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public void WriteLastSession_WithNoFolderOfCopies_MakesTheFolder()
    {
        using var temp = TempFolder.Create("projectfile");
        var (provider, _) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));

        ProjectFileWithTempFolder(provider, temp.Path).WriteLastSession();

        Assert.True(File.Exists(temp.PathOf(Path.Combine(AutoSaveFolder.TempFolderName, "quit.cmix"))));
    }

    [AvaloniaFact]
    public void WriteLastSession_AFolderThatCannotBeMadeTwoTimes_DoesNotThrowAndAddsNothingToTheLog()
    {
        using var temp = TempFolder.Create("projectfile");
        var (provider, _) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        // A file is in the place of the temp folder.
        var projectFile = ProjectFileWithTempFolder(provider, temp.File("file"));
        var log = provider.GetRequiredService<Log>();
        var entries = log.All.Count;

        projectFile.WriteLastSession();
        projectFile.WriteLastSession();

        Assert.Equal(entries, log.All.Count);
    }

    // The folder of the copies is the temp folder of the test.
    private (IServiceProvider Provider, Main ViewModel) ShowStudioWithCopies(TempFolder temp, FakeFileDialogManager dialogs) =>
        ShowStudio(services =>
        {
            services.AddSingleton(_ => new AutoSaveState { Folder = temp.Path });
            services.AddSingleton<IDialogService>(_ => new DialogService(dialogs));
        });

    // A project file with no chosen folder of copies, so the copies go to the folder CMiX in this temp folder.
    private static ProjectFile ProjectFileWithTempFolder(IServiceProvider provider, string tempFolder) =>
        new(provider.GetRequiredService<ProjectSession>(), provider.GetRequiredService<UnsavedChanges>(),
            provider.GetRequiredService<IDialogService>(), provider.GetRequiredService<IUnsavedChangesPrompt>(),
            provider.GetRequiredService<Log>(), new AutoSaveState(), LanguageScope.WatcherOf(new InterfaceState()), tempFolder);

    private static string WriteProject(TempFolder temp)
    {
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        return path;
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
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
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

    [Fact]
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
