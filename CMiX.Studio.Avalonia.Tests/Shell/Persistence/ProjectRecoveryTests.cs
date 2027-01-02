// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

public class ProjectRecoveryTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly InMemorySyncStore store = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_WithUnsavedChangesAndCancel_LoadsNothing()
    {
        using var temp = TempFolder.Create("project-recovery");
        var dialogs = new FakeFileDialogManager(WriteProject(temp));
        var (provider, viewModel) = ShowStudioWithCopies(temp, dialogs);
        AddFourCompositions(viewModel);

        await viewModel.MainMenu.Recovery.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(1, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Equal(0, dialogs.TimesShown);
        Assert.Equal(4, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_AChosenCopy_OpensTheDialogOnTheCopiesAndRecoversIt()
    {
        using var temp = TempFolder.Create("project-recovery");
        var dialogs = new FakeFileDialogManager(WriteProject(temp));
        var (_, viewModel) = ShowStudioWithCopies(temp, dialogs);

        await viewModel.MainMenu.Recovery.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(temp.Path, dialogs.LastOpenSettings?.SuggestedStartLocation?.LocalPath);
        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.True(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_ACancelledDialog_ChangesNothing()
    {
        using var temp = TempFolder.Create("project-recovery");
        var path = WriteProject(temp);
        var dialogs = new FakeFileDialogManager(null);
        var (_, viewModel) = ShowStudioWithCopies(temp, dialogs);
        await viewModel.ProjectFile.OpenProjectFromPath(path);

        await viewModel.MainMenu.Recovery.RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.TimesShown);
        Assert.Equal(1, CompositionsOf(viewModel.Project));
        Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task RecoverAutoSaveCommand_WithNoFolderOfCopies_OpensTheDialogWithNoStartLocation()
    {
        using var temp = TempFolder.Create("project-recovery");
        var dialogs = new FakeFileDialogManager(null);
        var (provider, _) = ShowStudioWithCopies(temp, dialogs);

        await RecoveryWithTempFolder(provider, temp.Path).RecoverAutoSaveCommand.ExecuteAsync(null);

        Assert.NotNull(dialogs.LastOpenSettings);
        Assert.Null(dialogs.LastOpenSettings.SuggestedStartLocation);
    }

    [AvaloniaFact]
    public async Task RecoverLastSessionCommand_WithNoQuitFileTwoTimes_AddsTheInfoAndChangesNothing()
    {
        using var temp = TempFolder.Create("project-recovery");
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        AddFourCompositions(viewModel);

        for (var call = 1; call <= 2; call++)
        {
            await viewModel.MainMenu.Recovery.RecoverLastSessionCommand.ExecuteAsync(null);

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
        using var temp = TempFolder.Create("project-recovery");
        File.Move(WriteProject(temp), ProjectCopyNames.QuitFile(temp.Path));
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        AddFourCompositions(viewModel);

        await viewModel.MainMenu.Recovery.RecoverLastSessionCommand.ExecuteAsync(null);

        Assert.Equal(1, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Equal(4, CompositionsOf(viewModel.Project));
    }

    [AvaloniaFact]
    public async Task WriteLastSession_ThenRecoverLastSessionCommand_LoadsTheProjectWithNoPathAndAsUnsaved()
    {
        using var temp = TempFolder.Create("project-recovery");
        var (provider, viewModel) = ShowStudioWithCopies(temp, new FakeFileDialogManager(null));
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        AddFourCompositions(viewModel);

        provider.GetRequiredService<ProjectCopies>().WriteLastSession();

        Assert.True(File.Exists(temp.PathOf("quit.cmix")));
        await viewModel.ProjectFile.NewProjectCommand.ExecuteAsync(null);
        Assert.Equal(0, CompositionsOf(viewModel.Project));

        await viewModel.MainMenu.Recovery.RecoverLastSessionCommand.ExecuteAsync(null);

        Assert.Equal(4, CompositionsOf(viewModel.Project));
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.True(viewModel.ProjectFile.HasUnsavedChanges);
    }

    // The folder of the copies is the temp folder of the test.
    private (IServiceProvider Provider, Main ViewModel) ShowStudioWithCopies(TempFolder temp, FakeFileDialogManager dialogs) =>
        ShowStudio(services =>
        {
            services.AddSingleton(_ => new AutoSaveState { Folder = temp.Path });
            services.AddSingleton<IDialogService>(_ => new DialogService(dialogs));
        });

    // A recovery with no chosen folder of copies, so the copies go to the folder CMiX in this temp folder.
    private static ProjectRecovery RecoveryWithTempFolder(IServiceProvider provider, string tempFolder) =>
        new(provider.GetRequiredService<ProjectFile>(),
            new ProjectCopies(provider.GetRequiredService<ProjectSession>(), new AutoSaveState(), tempFolder),
            provider.GetRequiredService<IDialogService>(), provider.GetRequiredService<Log>());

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
            viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
    }

    private static int CompositionsOf(Project project) => project.CompositionManager.ManagerData.Items.Count;
}
