// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

// The right click menu of a card of the start page.
public class ContextMenuProjectTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Third = @"Y:\third.cmix";
    private const string Gone = @"X:\gone.cmix";
    private const string Folder = @"Y:\Shows";

    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    private async Task<StartPageScreen> Show(params string[] paths)
    {
        screen = new StartPageScreen(null, Folder, _ => [new FoundProject(Third, default)], paths);
        WindowContext.SetContext(screen.Window, screen.Provider.GetRequiredService<WindowContext>());
        await screen.ShowAsync();
        return screen;
    }

    private static CardProject CardOf(StartPageScreen shown, string path) => shown.Cards.Single(card => ((ProjectCard)card.DataContext!).Path == path);
    private static IEnumerable<string> PathsOf(StartPageScreen shown) => shown.Page.Projects.Cards.Select(card => card.Path);
    private static PinnedProjects PinsOf(StartPageScreen shown) => shown.Provider.GetRequiredService<PinnedProjects>();
    private static Log LogOf(StartPageScreen shown) => shown.Provider.GetRequiredService<Log>();

    // The open menu of the card, else null.
    private static ContextMenu? MenuOf(StartPageScreen shown, string path)
    {
        var menu = ((Control)CardOf(shown, path).GetVisualParent()!).ContextMenu;
        return menu?.IsOpen == true ? menu : null;
    }

    private static ContextMenu RightClick(StartPageScreen shown, string path)
    {
        shown.Window.RightClick(CardOf(shown, path));
        return Assert.IsType<ContextMenu>(MenuOf(shown, path));
    }

    private static void Pick(StartPageScreen shown, string path, string id)
    {
        var menu = RightClick(shown, path);
        MenuEntries.Click(MenuEntries.ById(menu.Items, id));
        shown.Window.Settle();
        Assert.False(menu.IsOpen);
    }

    private static IEnumerable<string> EntriesOf(ContextMenu menu) =>
        menu.Items.OfType<MenuItem>().Select(entry => entry.IsEnabled ? $"{entry.Header}" : $"({entry.Header})");

    [AvaloniaFact]
    public async Task RightClick_ACard_ShowsTheEntriesThatRun()
    {
        var shown = await Show(First, Gone);

        var menu = RightClick(shown, First);

        Assert.Equal("first", PopupTitle.GetText(menu));
        Assert.Equal(["Open", "Pin", "Show in Folder", "Remove from List"], EntriesOf(menu));
        Assert.True(shown.Page.IsOpen);
        Assert.Null(shown.Page.Opener.OpeningCard);
    }

    [AvaloniaFact]
    public async Task RightClick_ACardOfAMissingFile_GreysOpenAndShowInFolder()
    {
        var shown = await Show(First, Gone);
        Assert.False(CardOf(shown, Gone).IsEffectivelyEnabled);
        var before = shown.Page.Card;

        var menu = RightClick(shown, Gone);

        Assert.Equal(["(Open)", "Pin", "(Show in Folder)", "Remove from List"], EntriesOf(menu));
        Assert.Same(before, shown.Page.Card);
    }

    [AvaloniaFact]
    public async Task RightClick_InTheListProjectsFolder_GreysRemoveFromList()
    {
        var shown = await Show(First);
        shown.Page.Projects.Choice.Source = ProjectSource.Folder;
        await shown.UntilAsync(() => PathsOf(shown).SequenceEqual([Third]));

        Assert.Equal(["Open", "Pin", "Show in Folder", "(Remove from List)"], EntriesOf(RightClick(shown, Third)));
    }

    [AvaloniaFact]
    public async Task RightClick_AnotherCardThanTheFocusedOne_KeepsItInTheLargePicture()
    {
        var shown = await Show(First, Second);
        Assert.True(CardOf(shown, First).IsFocused);

        RightClick(shown, Second);
        Assert.Equal(Second, shown.Page.Card?.Path);
        shown.Window.Press(PhysicalKey.Escape);

        Assert.Null(MenuOf(shown, Second));
        Assert.Equal(Second, shown.Page.Card?.Path);
        Assert.True(shown.Page.IsOpen);
    }

    [AvaloniaFact]
    public async Task Press_TheMenuKeyOnACard_OpensItsMenu()
    {
        var shown = await Show(First, Second);
        CardOf(shown, Second).Focus();

        shown.Window.Press(PhysicalKey.ContextMenu);

        Assert.NotNull(MenuOf(shown, Second));
        Assert.Null(MenuOf(shown, First));
    }

    [AvaloniaFact]
    public async Task Open_WithUnsavedChanges_AsksAsAClickDoes()
    {
        var shown = await Show(First, Second);
        shown.Provider.GetRequiredService<CMiX.Core.Compositing.Project>().CompositionManager.Edits.AddItem(typeof(CMiX.Core.Compositing.Composition));
        var prompt = shown.Provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();

        Pick(shown, Second, "project.open");

        Assert.Equal(1, prompt.TimesAsked);
        Assert.Equal(Second, shown.Page.Opener.OpeningCard?.Path);
        prompt.HeldAnswer.SetResult(UnsavedChangesChoice.Cancel);
        await shown.UntilAsync(() => shown.Page.Opener.OpeningCard is null);
    }

    [AvaloniaFact]
    public async Task Pin_ThenUnpin_MovesTheCardAndKeepsTheFocusOnIt()
    {
        var shown = await Show(First, Second);

        Pick(shown, Second, "project.pin");
        Assert.Equal([Second, First], PathsOf(shown));
        Assert.True(CardOf(shown, Second).IsFocused);
        Assert.Contains("Unpin", EntriesOf(RightClick(shown, Second)));
        shown.Window.Press(PhysicalKey.Escape);

        Pick(shown, Second, "project.pin");
        Assert.Equal([First, Second], PathsOf(shown));
        Assert.Empty(PinsOf(shown).Paths);
    }

    [AvaloniaFact]
    public async Task Pin_ACardOfAMissingFile_PinsItAndGivesTheFocusToThePage()
    {
        var shown = await Show(First, Gone);

        Pick(shown, Gone, "project.pin");

        Assert.Equal([Gone, First], PathsOf(shown));
        Assert.True(shown.View.IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(Second)]
    [InlineData(Gone)]
    public async Task RemoveFromList_APinnedCard_RemovesItAndGivesTheFocusToThePage(string path)
    {
        var shown = await Show(First, path);
        PinsOf(shown).Toggle(path);
        shown.Window.Settle();

        Pick(shown, path, "project.remove");

        Assert.Equal([First], PathsOf(shown));
        Assert.Empty(PinsOf(shown).Paths);
        Assert.True(shown.View.IsFocused);
        Assert.Equal(First, shown.Page.Card?.Path);
        shown.Window.Press(PhysicalKey.Enter);
        Assert.Null(shown.Page.Opener.OpeningCard);
    }

    [AvaloniaFact]
    public async Task RemoveFromList_TheOpenProject_KeepsTheProjectAndShowsTheFirstCardThenWelcome()
    {
        var shown = await Show(First, Second);
        shown.ProjectFile.ProjectPath = Second;
        shown.Window.Settle();
        Assert.True(shown.Page.IsCardOpenProject);

        Pick(shown, Second, "project.remove");
        Assert.Equal([First], PathsOf(shown));
        Assert.Equal(Second, shown.ProjectFile.ProjectPath);
        Assert.Equal(First, shown.Page.Card?.Path);

        Pick(shown, First, "project.remove");
        Assert.Empty(PathsOf(shown));
        Assert.Null(shown.Page.Card);
        Assert.Equal(Second, shown.ProjectFile.ProjectPath);
        Assert.True(shown.Page.IsOpen);
    }

    // The headless window has no launcher, so its answer is false.
    [AvaloniaFact]
    public async Task ShowInFolder_NoLauncher_SaysItInTheLog()
    {
        var shown = await Show(First);

        Pick(shown, First, "project.folder");
        await shown.UntilAsync(() => LogOf(shown).All.Count > 0);

        Assert.Equal(@"The folder Y:\ cannot be opened.", Assert.Single(LogOf(shown).All).Text);
    }

    [AvaloniaFact]
    public async Task OpenFolderAsync_AFolder_GivesItToTheLauncherAndLogsNothing()
    {
        var log = new Log(TimeProvider.System);
        var launcher = new FakeLauncher();
        var folder = AppContext.BaseDirectory.TrimEnd('\\');

        await ContextMenuProject.OpenFolderAsync(launcher, log, folder);

        Assert.Equal(folder, launcher.Folder?.TrimEnd('\\'));
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public async Task OpenFolderAsync_ALauncherThatThrows_SaysTheErrorInTheLog()
    {
        var log = new Log(TimeProvider.System);
        var folder = AppContext.BaseDirectory;

        await ContextMenuProject.OpenFolderAsync(new FakeLauncher { Error = new InvalidOperationException("No access") }, log, folder);

        Assert.Equal($"Show in Folder: {folder}: No access", Assert.Single(log.All).Text);
    }

    private sealed class FakeLauncher : ILauncher
    {
        public Exception? Error { get; init; }
        public string? Folder { get; private set; }

        public Task<bool> LaunchUriAsync(Uri uri) => throw new NotSupportedException();

        public Task<bool> LaunchFileAsync(IStorageItem storageItem)
        {
            if (Error is not null)
                throw Error;

            Folder = storageItem.TryGetLocalPath();
            return Task.FromResult(true);
        }
    }
}
