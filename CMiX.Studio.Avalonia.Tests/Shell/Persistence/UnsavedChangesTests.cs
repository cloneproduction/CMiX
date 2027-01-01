using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Integration;
using CMiX.Studio.Avalonia.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// The project has unsaved changes when it differs from the last time it was saved, opened or started new.
public class UnsavedChangesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void ARunningSession_HasNoChanges_UntilSomethingIsEdited()
    {
        var (provider, _, _) = windows.ShowMainWindow();

        Assert.False(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }

    [AvaloniaFact]
    public void HasChanges_AnEdit_IsTrue()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();

        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));

        Assert.True(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }

    [AvaloniaFact]
    public void HasChanges_AnEditThatIsUndone_IsFalse()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));

        provider.GetRequiredService<CMiX.Foundation.Undo.UndoManager>().Undo();

        Assert.False(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }

    [AvaloniaFact]
    public void MarkSaved_AfterAnEdit_TakesTheCurrentStateAsTheSavedOne()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var unsaved = provider.GetRequiredService<UnsavedChanges>();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));

        unsaved.MarkSaved();

        Assert.False(unsaved.HasChanges);
    }

    [AvaloniaFact]
    public void MarkUnsaved_WithNoEdit_CountsAsChangedUntilTheNextMarkSaved()
    {
        var (provider, _, _) = windows.ShowMainWindow();
        var unsaved = provider.GetRequiredService<UnsavedChanges>();

        unsaved.MarkUnsaved();
        Assert.True(unsaved.HasChanges);

        unsaved.MarkSaved();
        Assert.False(unsaved.HasChanges);
    }

    [AvaloniaFact]
    public void HasChanges_ARunningSessionOverTenFrames_StaysFalse()
    {
        var (provider, _, _) = windows.ShowMainWindow();
        var unsaved = provider.GetRequiredService<UnsavedChanges>();

        for (var i = 0; i < 10; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Assert.False(unsaved.HasChanges);
        }
    }

    [AvaloniaFact]
    public async Task OpeningAFile_IsNoChange_AndSavingAfterAnEditClearsTheChange()
    {
        using var temp = TempFolder.Create("unsaved");
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithRenamedOutputMappings(path);
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var unsaved = provider.GetRequiredService<UnsavedChanges>();

        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();
        Assert.False(unsaved.HasChanges);

        viewModel.Project.OutputMappingManager.Items[0].Name.Value = "Changed";
        Assert.True(unsaved.HasChanges);

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)viewModel.ProjectFile.SaveProjectCommand).ExecuteAsync(null);
        Assert.False(unsaved.HasChanges);
    }

    // The last layer is the selected item of its list, so each click here changes the selected item of the list.
    [AvaloniaFact]
    public void HasChanges_AClickOnARowThatIsNotTheSelectedItemOfItsList_IsFalse()
    {
        var screen = TreeMainScreen.Show(windows, layers: 3);
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        var layers = screen.Composition.LayerManager.ManagerData;
        unsaved.MarkSaved();
        Assert.Equal(2, layers.SelectedIndex);

        screen.Tree.Selection.SelectByClick(screen.LayerNode(0));
        TestServiceProviderFactory.Pump();

        Assert.Equal(0, layers.SelectedIndex);
        Assert.False(unsaved.HasChanges);

        screen.Tree.Selection.SelectByClick(screen.LayerNode(1));
        TestServiceProviderFactory.Pump();

        Assert.Equal(1, layers.SelectedIndex);
        Assert.False(unsaved.HasChanges);
    }

    [AvaloniaFact]
    public void HasChanges_AnEditAfterAClickOnARow_IsTrue()
    {
        var screen = TreeMainScreen.Show(windows, layers: 3);
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();
        screen.Tree.Selection.SelectByClick(screen.LayerNode(0));
        TestServiceProviderFactory.Pump();
        Assert.False(unsaved.HasChanges);

        screen.ViewModel.Project.OutputMappingManager.Items[0].Name.Value = "Changed";

        Assert.True(unsaved.HasChanges);
    }

    [AvaloniaFact]
    public void NewProject_WithChanges_IsTheSavedState()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        Assert.True(provider.GetRequiredService<UnsavedChanges>().HasChanges);
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;

        viewModel.ProjectFile.NewProjectCommand.Execute(null);
        TestServiceProviderFactory.Pump();

        Assert.False(provider.GetRequiredService<UnsavedChanges>().HasChanges);
    }
}
