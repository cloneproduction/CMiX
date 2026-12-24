// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Networking;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Integration;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// An entry of the main menu holds the command of its source. The title bar shows the open project.
public class MenuMainBindingTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static ICommand ExpectedCommand(Main viewModel, string top, string entry) => (top, entry) switch
    {
        ("File", "New") => viewModel.ProjectFile.NewProjectCommand,
        ("File", "Open") => viewModel.ProjectFile.OpenProjectCommand,
        ("File", "Save") => viewModel.ProjectFile.SaveProjectCommand,
        ("File", "Save As") => viewModel.ProjectFile.SaveAsProjectCommand,
        ("File", "Quit") => viewModel.MainMenu.QuitCommand,
        ("Edit", "Undo") => viewModel.UndoCommand,
        ("Edit", "Redo") => viewModel.RedoCommand,
        ("Edit", "Preferences") => viewModel.MainMenu.Preferences.OpenCommand,
        ("Edit", "About CMiX") => viewModel.MainMenu.ShowAboutCommand,
        _ => throw new ArgumentOutOfRangeException(nameof(entry), $"{top} > {entry}")
    };

    private static TextBlockTrimmed TitleBarText(Window window) =>
        window.FindControl<Border>("titleBar")!.GetVisualDescendants().OfType<TextBlockTrimmed>().Single();

    [AvaloniaTheory]
    [InlineData("File", "New")]
    [InlineData("File", "Open")]
    [InlineData("File", "Save")]
    [InlineData("File", "Save As")]
    [InlineData("File", "Quit")]
    [InlineData("Edit", "Undo")]
    [InlineData("Edit", "Redo")]
    [InlineData("Edit", "Preferences")]
    [InlineData("Edit", "About CMiX")]
    public void Open_AMenuMainEntry_HoldsTheCommandOfItsSource(string top, string entry)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var menuItem = MenuMainEntries.OpenEntry(window, top, entry);

        Assert.Same(ExpectedCommand(viewModel, top, entry), menuItem.Command);
    }

    [AvaloniaFact]
    public void Open_TheRecoverEntry_ShowsItsEntriesWithTheirCommandsAndTheLookOfTheMenu()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var entries = MenuMainEntries.OpenSubmenu(window, "File", "Recover");
        var open = MenuMainEntries.OpenEntry(window, "File", "Open");

        Assert.Equal(["Last Session", "Auto Save"], entries.Select(item => (string?)item.Header));
        Assert.Equal(
            new ICommand?[] { viewModel.ProjectFile.RecoverLastSessionCommand, viewModel.ProjectFile.RecoverAutoSaveCommand },
            entries.Select(item => item.Command));
        Assert.All(entries, item => Assert.True(item.IsEffectivelyVisible));
        Assert.All(entries, item => Assert.Equal(open.Bounds.Height, item.Bounds.Height));
    }

    [AvaloniaFact]
    public void Show_TheMainWindow_HasTheTopItemsFileAndEdit()
    {
        var (_, window, _) = windows.ShowMainWindow();

        var headers = window.GetVisualDescendants().OfType<Menu>().First().Items.OfType<MenuItem>().Select(item => (string?)item.Header);

        Assert.Equal(["File", "Edit"], headers);
    }

    [AvaloniaTheory]
    [InlineData("File", "New,Open,-,Save,Save As,Recover,-,Quit")]
    [InlineData("Edit", "Undo,Redo,-,Preferences,-,About CMiX")]
    public void Open_ATopItem_ShowsItsEntriesInOrder(string top, string entries)
    {
        var (_, window, _) = windows.ShowMainWindow();

        var headers = MenuMainEntries.EntriesOf(window, top).Select(item => (string?)item.Header);

        Assert.Equal(entries.Split(','), headers);
    }

    [AvaloniaTheory]
    [InlineData("File", "New", "New")]
    [InlineData("File", "Open", "Folder_Opened")]
    [InlineData("File", "Save", "Save")]
    [InlineData("File", "Save As", "SaveAs")]
    [InlineData("File", "Quit", "Power")]
    [InlineData("Edit", "Undo", "Undo")]
    [InlineData("Edit", "Redo", "Redo")]
    [InlineData("Edit", "Preferences", "Settings")]
    [InlineData("Edit", "About CMiX", "Info")]
    public void Open_AMenuMainEntry_ShowsItsIcon(string top, string entry, string iconKey)
    {
        var (_, window, _) = windows.ShowMainWindow();

        var menuItem = MenuMainEntries.OpenEntry(window, top, entry);

        Assert.Equal(iconKey, (menuItem.Icon as AppIcon)?.IconKey);
    }

    [AvaloniaFact]
    public void Open_AMenuMainEntry_DrawsItsIconAtIconSize()
    {
        var (_, window, _) = windows.ShowMainWindow();

        var icon = Assert.IsType<AppIcon>(MenuMainEntries.OpenEntry(window, "File", "Open").Icon);
        TestServiceProviderFactory.Pump();

        Assert.True(icon.IsEffectivelyVisible);
        Assert.Equal((double)window.FindResource("IconSize")!, icon.Size);
        Assert.Equal(icon.Size, icon.Bounds.Width);
    }

    [AvaloniaFact]
    public void UndoItem_WithAnEmptyStack_IsDisabledUntilAStepIsPushed()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        // The command sets IsEffectivelyEnabled. IsEnabled stays true.
        Assert.False(MenuMainEntries.OpenEntry(window, "Edit", "Undo").IsEffectivelyEnabled);
        Assert.False(MenuMainEntries.OpenEntry(window, "Edit", "Redo").IsEffectivelyEnabled);

        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
        TestServiceProviderFactory.Pump();

        Assert.True(MenuMainEntries.OpenEntry(window, "Edit", "Undo").IsEffectivelyEnabled);
        Assert.False(MenuMainEntries.OpenEntry(window, "Edit", "Redo").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void QuitCommand_Execute_RaisesQuitRequested()
    {
        var menu = TestServiceProviderFactory.Create().GetRequiredService<MainMenu>();
        var raised = 0;
        menu.QuitRequested += (_, _) => raised++;

        menu.QuitCommand.Execute(null);

        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AFile_ShowsItsNameInTheTitleBarAndItsPathInTheToolTip()
    {
        using var temp = TempFolder.Create("mainmenu");
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        var (_, window, viewModel) = windows.ShowMainWindow();
        Assert.Equal("CMiX - (Unsaved)", TitleBarText(window).Text);

        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();

        Assert.Equal($"CMiX - {Path.GetFileName(path)}", TitleBarText(window).Text);
        Assert.Equal(path, TitleBarText(window).ToolTipText);
    }

    [AvaloniaFact]
    public async Task SaveAsProjectCommand_ANewPath_ShowsItsNameInTheTitleBarAndItsPathInTheToolTip()
    {
        using var temp = TempFolder.Create("mainmenu");
        var path = temp.PathOf("project.cmix");
        var newPath = temp.PathOf("saved.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        var (_, window, viewModel) = windows.ShowMainWindow(services =>
            services.AddSingleton<IDialogService>(_ => new DialogService(new FakeFileDialogManager(newPath))));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();

        await ((IAsyncRelayCommand)viewModel.ProjectFile.SaveAsProjectCommand).ExecuteAsync(null);
        TestServiceProviderFactory.Pump();

        Assert.True(File.Exists(newPath));
        Assert.Equal($"CMiX - {Path.GetFileName(newPath)}", TitleBarText(window).Text);
        Assert.Equal(newPath, TitleBarText(window).ToolTipText);
    }

    [AvaloniaFact]
    public async Task SaveAsProjectCommand_AWriteFailure_KeepsTheOldPathAndShowsTheEntry()
    {
        using var temp = TempFolder.Create("mainmenu");
        var path = temp.PathOf("project.cmix");
        var badPath = temp.PathOf(Path.Combine("missing", "project.cmix"));
        ProjectFixtures.WriteProjectWithTextures(path);
        var (provider, window, viewModel) = windows.ShowMainWindow(services =>
            services.AddSingleton<IDialogService>(_ => new DialogService(new FakeFileDialogManager(badPath))));
        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();

        await ((IAsyncRelayCommand)viewModel.ProjectFile.SaveAsProjectCommand).ExecuteAsync(null);
        TestServiceProviderFactory.Pump();

        var entry = Assert.IsType<LogEntry>(provider.GetRequiredService<Log>().Latest);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.StartsWith("Save Project: ", entry.Text);
        Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        Assert.Equal($"CMiX - {Path.GetFileName(path)}", TitleBarText(window).Text);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AnApplyFailureAfterAGoodParse_LeavesThePathNullAndShowsTheEntry()
    {
        using var temp = TempFolder.Create("mainmenu");
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        var (provider, _, viewModel) = windows.ShowMainWindow(services =>
            services.AddSingleton<ISyncTarget, ThrowingSyncTarget>());
        viewModel.ProjectFile.ProjectPath = "earlier.cmix";

        await viewModel.ProjectFile.OpenProjectFromPath(path);

        var entry = Assert.IsType<LogEntry>(provider.GetRequiredService<Log>().Latest);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal($"Open Project: {Path.GetFileName(path)}: The apply failed.", entry.Text);
        Assert.Null(viewModel.ProjectFile.ProjectPath);
        Assert.Empty(viewModel.Project.CompositionManager.ManagerData.Items);
        Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AfterATextureOfTheTexturesTab_RemovesTheTexture()
    {
        using var temp = TempFolder.Create("mainmenu");
        var path = temp.PathOf("project.cmix");
        ProjectFixtures.WriteProjectWithTextures(path);
        var (_, _, viewModel) = windows.ShowMainWindow();
        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
        var texture = Assert.Single(viewModel.TextureManager.ManagerData.Items);
        TestServiceProviderFactory.Pump();
        Assert.Contains(viewModel.ControlRepository.Textures, item => ReferenceEquals(item, texture));

        await viewModel.ProjectFile.OpenProjectFromPath(path);
        TestServiceProviderFactory.Pump();

        Assert.Empty(viewModel.TextureManager.ManagerData.Items);
        Assert.DoesNotContain(viewModel.ControlRepository.Textures, item => ReferenceEquals(item, texture));
    }
}
