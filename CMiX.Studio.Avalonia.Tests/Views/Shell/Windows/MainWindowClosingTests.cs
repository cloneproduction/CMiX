using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Integration;
using CMiX.Studio.Avalonia.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The cross button, Alt+F4 and the close command all close the window. With unsaved changes the user is asked first.
// The New and the Open commands ask in the same way.
public class MainWindowClosingTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static Task<bool> ClosesWithin(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, TimeSpan time) => ClosesWithin(window, window.Close, time);

    private static async Task<bool> ClosesWithin(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, Action close, TimeSpan time)
    {
        var closed = false;
        window.Closed += (_, _) => closed = true;
        close();

        var until = DateTime.UtcNow + time;
        while (!closed && DateTime.UtcNow < until)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Yield();
        }

        return closed;
    }

    private (CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, FakeUnsavedChangesPrompt Prompt, CMiX.Studio.Avalonia.Shell.Windows.Main ViewModel) ShowWithChanges(UnsavedChangesChoice answer)
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.Answer = answer;
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        return (window, prompt, viewModel);
    }

    [AvaloniaFact]
    public async Task Close_WithoutChanges_ClosesAtOnceWithoutAsking()
    {
        var (provider, window, _) = windows.ShowMainWindow();

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.Equal(0, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
    }

    [AvaloniaFact]
    public async Task Close_TheWindow_WritesTheLastSessionIntoTheChosenFolder()
    {
        using var temp = TempFolder.Create("closing");
        var (provider, window, viewModel) = windows.ShowMainWindow();
        provider.GetRequiredService<AutoSaveState>().ChooseFolder(temp.Path);
        viewModel.Project.Name.Value = "The last session";
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.Contains("The last session", ProjectArchive.ReadProject(temp.PathOf("quit.cmix")));
    }

    // A folder in the place of quit.cmix makes the write fail.
    [AvaloniaFact]
    public async Task Close_WithAFolderThatRefusesTheWrite_ClosesTheWindow()
    {
        using var temp = TempFolder.Create("closing");
        temp.Folder("quit.cmix");
        var (provider, window, _) = windows.ShowMainWindow();
        provider.GetRequiredService<AutoSaveState>().ChooseFolder(temp.Path);

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.False(File.Exists(temp.PathOf("quit.cmix")));
    }

    [AvaloniaFact]
    public async Task Close_WithChangesAndCancel_KeepsTheWindowOpen()
    {
        var (window, prompt, _) = ShowWithChanges(UnsavedChangesChoice.Cancel);

        var closed = await ClosesWithin(window, TimeSpan.FromMilliseconds(400));

        Assert.False(closed);
        Assert.True(window.IsVisible);
        Assert.Equal(1, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public async Task Close_TwiceWhileThePromptIsOpen_AsksOnce()
    {
        var (window, prompt, _) = ShowWithChanges(UnsavedChangesChoice.DontSave);
        prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();

        var closedWhileOpen = await ClosesWithin(window, () => { window.Close(); window.Close(); }, TimeSpan.FromMilliseconds(400));
        prompt.HeldAnswer.SetResult(UnsavedChangesChoice.DontSave);
        var closed = await ClosesWithin(window, () => { }, TimeSpan.FromSeconds(2));

        Assert.False(closedWhileOpen);
        Assert.True(closed);
        Assert.Equal(1, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public async Task Close_AfterAPromptThatFails_AsksAgainAndClosesTheWindow()
    {
        var (window, prompt, _) = ShowWithChanges(UnsavedChangesChoice.DontSave);
        prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();
        await ClosesWithin(window, TimeSpan.FromMilliseconds(200));
        prompt.HeldAnswer.SetException(new IOException("The prompt fails."));
        try
        {
            await ClosesWithin(window, () => { }, TimeSpan.FromMilliseconds(200));
        }
        catch (IOException)
        {
        }
        prompt.HeldAnswer = null;

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.Equal(2, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public async Task Close_WithChangesAndDontSave_ClosesTheWindow()
    {
        var (window, prompt, _) = ShowWithChanges(UnsavedChangesChoice.DontSave);

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.Equal(1, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public async Task Close_WithChangesAndSave_WritesTheFileThenClosesTheWindow()
    {
        using var temp = TempFolder.Create("closing");
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithRenamedOutputMappings(path);
        var (provider, window, viewModel) = windows.ShowMainWindow();
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.Save;
        viewModel.Project.OutputMappingManager.Items[0].Name.Value = "Saved on close";

        var closed = await ClosesWithin(window, TimeSpan.FromSeconds(5));

        Assert.True(closed);
        Assert.Contains("Saved on close", ProjectArchive.ReadProject(path));
    }

    [AvaloniaFact]
    public async Task QuitCommand_WithChanges_AsksThenClosesTheWindow()
    {
        var (window, prompt, viewModel) = ShowWithChanges(UnsavedChangesChoice.DontSave);

        var closed = await ClosesWithin(window, () => viewModel.MainMenu.QuitCommand.Execute(null), TimeSpan.FromSeconds(2));

        Assert.True(closed);
        Assert.Equal(1, prompt.TimesAsked);
    }

    [AvaloniaFact]
    public void NewProjectCommand_WithUnsavedChangesAndCancel_KeepsTheProject()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();

        viewModel.ProjectFile.NewProjectCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.Equal(1, prompt.TimesAsked);
        Assert.Single(viewModel.Project.CompositionManager.ManagerData.Items);
        Assert.True(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }

    [AvaloniaFact]
    public void NewProjectCommand_WithoutChanges_DoesNotAsk()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();

        viewModel.ProjectFile.NewProjectCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.Equal(0, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
    }

    [AvaloniaFact]
    public async Task OpenProjectCommand_WithUnsavedChangesAndCancel_DoesNotShowTheFileDialog()
    {
        var dialogs = new FakeFileDialogManager("never.cmix");
        var (provider, _, viewModel) = windows.ShowMainWindow(services =>
            services.AddSingleton<IDialogService>(_ => new DialogService(dialogs)));
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));

        await ((IAsyncRelayCommand)viewModel.ProjectFile.OpenProjectCommand).ExecuteAsync(null);

        Assert.Equal(1, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Equal(0, dialogs.TimesShown);
        Assert.Single(viewModel.Project.CompositionManager.ManagerData.Items);
    }
}
