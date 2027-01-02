// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class StartPageTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Third = @"Y:\third.cmix";
    private const string Gone = @"X:\gone.cmix";

    private readonly TempFolder temp = TempFolder.Create("startpage");

    public void Dispose() => temp.Dispose();

    [AvaloniaFact]
    public void Open_NothingRecent_ShowsNoCard()
    {
        var page = PageOf(Create());
        Assert.False(page.IsOpen);

        page.Open();

        Assert.True(page.IsOpen);
        Assert.Empty(page.Projects.Cards);
        Assert.Null(page.Card);
        Assert.False(page.IsCardOpenProject);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_ABrokenFile_KeepsThePageAndTheProject()
    {
        var provider = Create();
        var (page, projectFile) = (PageOf(provider), FileOf(provider));
        var path = WriteProject(provider);
        await projectFile.OpenProjectFromPath(path);
        page.Open();

        await projectFile.OpenProjectFromPath(temp.File("broken.cmix", "not a project"));

        Assert.True(page.IsOpen);
        Assert.Equal(path, projectFile.ProjectPath);
        Assert.Single(CompositionsOf(provider));
        Assert.Equal(LogLevel.Error, provider.GetRequiredService<Log>().Latest?.Level);
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AGoodFileTwoTimes_ClosesThePageEachTime()
    {
        var provider = Create();
        var page = PageOf(provider);
        var path = WriteProject(provider);

        for (var round = 1; round <= 2; round++)
        {
            page.Open();
            await FileOf(provider).OpenProjectFromPath(path);
            Assert.False(page.IsOpen);
        }
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AFileThatDoesNotLoad_ClosesThePageOnAnEmptyProject()
    {
        var path = WriteProject(Create());
        var provider = Create(services => services.AddSingleton<ISyncTarget, ThrowingSyncTarget>());
        AddComposition(provider);
        var page = PageOf(provider);
        page.Open();

        await FileOf(provider).OpenProjectFromPath(path);

        Assert.False(page.IsOpen);
        Assert.Empty(CompositionsOf(provider));
        Assert.Null(FileOf(provider).ProjectPath);
        Assert.Equal("Open Project: show.cmix: The apply failed.", provider.GetRequiredService<Log>().Latest?.Text);
    }

    [AvaloniaFact]
    public async Task NewProject_OnThePage_ClosesItOnlyWhenTheUserAgrees()
    {
        var provider = Create();
        AddComposition(provider);
        var page = PageOf(provider);
        page.Open();

        await FileOf(provider).NewProjectCommand.ExecuteAsync(null);
        Assert.True(page.IsOpen);
        Assert.Single(CompositionsOf(provider));

        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        await FileOf(provider).NewProjectCommand.ExecuteAsync(null);
        Assert.False(page.IsOpen);
        Assert.Empty(CompositionsOf(provider));
    }

    [AvaloniaFact]
    public async Task Pull_ThatDoesNotJoin_KeepsThePage()
    {
        var provider = Create();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        var page = PageOf(provider);
        page.Open();

        await provider.GetRequiredService<SyncSetup>().PullCommand.ExecuteAsync(null);

        Assert.True(page.IsOpen);
    }

    // Load from Engine ends with ClearPath.
    [AvaloniaFact]
    public void ClearPath_OnThePage_ClosesIt()
    {
        var provider = Create();
        var page = PageOf(provider);
        page.Open();

        FileOf(provider).ClearPath();

        Assert.False(page.IsOpen);
    }

    [AvaloniaFact]
    public void Toggle_TwoTimes_ShowsThePageThenTheSameProject()
    {
        var provider = Create();
        AddComposition(provider);
        var composition = Assert.Single(CompositionsOf(provider));
        var (page, projectFile) = (PageOf(provider), FileOf(provider));
        projectFile.ProjectPath = First;
        var replaced = 0;
        projectFile.Replaced += () => replaced++;

        page.ToggleCommand.Execute(null);
        Assert.True(page.IsOpen);
        page.ToggleCommand.Execute(null);

        Assert.False(page.IsOpen);
        Assert.Same(composition, Assert.Single(CompositionsOf(provider)));
        Assert.Equal(First, projectFile.ProjectPath);
        Assert.Equal(0, replaced);
    }

    [AvaloniaFact]
    public async Task OpenCardCommand_TheCardOfTheOpenProject_ClosesThePageAndKeepsTheChanges()
    {
        var provider = Create(First, Second);
        var (page, projectFile) = (PageOf(provider), FileOf(provider));
        projectFile.ProjectPath = Second;
        AddComposition(provider);
        var composition = Assert.Single(CompositionsOf(provider));
        provider.GetRequiredService<SyncPeer>().IsJoined = true;
        page.Open();

        await page.OpenCardCommand.ExecuteAsync(page.Card);

        Assert.False(page.IsOpen);
        Assert.Equal(0, provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.Empty(provider.GetRequiredService<FakeRunningShowPrompt>().Asked);
        Assert.Same(composition, Assert.Single(CompositionsOf(provider)));
        Assert.Equal(Second, projectFile.ProjectPath);
        Assert.True(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task OpenCardCommand_TheOpenProjectWhileAnotherCardOpens_KeepsThePage()
    {
        var provider = Create(First, Second);
        var page = PageOf(provider);
        FileOf(provider).ProjectPath = Second;
        AddComposition(provider);
        var answer = new TaskCompletionSource<UnsavedChangesChoice>();
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().HeldAnswer = answer;
        page.Open();

        var opening = page.OpenCardCommand.ExecuteAsync(page.Projects.Cards.Single(card => card.Path == First));
        await page.OpenCardCommand.ExecuteAsync(page.Card);
        Assert.True(page.IsOpen);

        answer.SetResult(UnsavedChangesChoice.Cancel);
        await opening;
        Assert.True(page.IsOpen);
        await page.OpenCardCommand.ExecuteAsync(page.Card);
        Assert.False(page.IsOpen);
    }

    [AvaloniaFact]
    public void Card_APointedCardAndAnOpenProject_IsThePointedThenTheOpenThenTheFirst()
    {
        var provider = Create(First, Second, Third);
        var (page, projectFile) = (PageOf(provider), FileOf(provider));
        page.Open();
        var cards = page.Projects.Cards;

        projectFile.ProjectPath = Second.ToUpperInvariant();
        Assert.Same(cards[1], page.Card);
        Assert.True(page.IsCardOpenProject);

        page.PointedCard = cards[2];
        Assert.Same(cards[2], page.Card);
        Assert.False(page.IsCardOpenProject);

        page.PointedCard = null;
        Assert.Same(cards[1], page.Card);

        projectFile.ProjectPath = null;
        Assert.Same(cards[0], page.Card);
        Assert.False(page.IsCardOpenProject);
    }

    [AvaloniaFact]
    public void Card_EachChange_RaisesPropertyChanged()
    {
        var provider = Create(First, Second);
        var page = PageOf(provider);
        page.Open();
        var raised = new List<string?>();
        page.PropertyChanged += (_, change) => raised.Add(change.PropertyName);

        page.PointedCard = page.Projects.Cards[1];
        AssertRaisedCard(raised);

        FileOf(provider).ProjectPath = Second;
        AssertRaisedCard(raised);
    }

    [AvaloniaFact]
    public async Task Card_AFileThatIsGone_IsNeverTaken()
    {
        var provider = Create(Gone, Second);
        var page = PageOf(provider);
        page.Open();
        var (gone, second) = (page.Projects.Cards[0], page.Projects.Cards[1]);
        Assert.Same(gone, page.Card);
        var shown = new List<ProjectCard?>();
        page.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(StartPage.Card))
                shown.Add(page.Card);
        };

        await WaitUntil(() => gone.IsMissing && second.SavedAt is not null);
        Assert.Same(second, shown[^1]);

        page.PointedCard = gone;
        Assert.Same(second, page.Card);
        FileOf(provider).ProjectPath = Gone;
        Assert.Same(second, page.Card);
        Assert.False(page.IsCardOpenProject);
    }

    [AvaloniaFact]
    public async Task Card_OnlyFilesThatAreGone_IsNull()
    {
        var page = PageOf(Create(Gone));

        page.Open();
        await WaitUntil(() => page.Projects.Cards[0].IsMissing);

        Assert.Null(page.Card);
    }

    [AvaloniaFact]
    public void Card_APointedCardThatLeavesTheList_DoesNotStay()
    {
        var provider = Create(First, Second);
        var page = PageOf(provider);
        page.Open();
        page.PointedCard = page.Projects.Cards[1];
        var raised = new List<string?>();
        page.PropertyChanged += (_, change) => raised.Add(change.PropertyName);

        provider.GetRequiredService<SettingsFile<StartPageSettings>>()
            .Change(settings => settings.RecentProjects.RemoveAll(project => project.Path == Second));
        page.Projects.Refresh();

        Assert.Equal(First, page.Card?.Path);
        AssertRaisedCard(raised);
    }

    [AvaloniaFact]
    public async Task Card_ThePointedCardOfTheFolder_ComesBeforeTheOpenProject()
    {
        var (page, projectFile) = await OpenOnTheFolder([Second, Third], First);
        projectFile.ProjectPath = Second;

        page.PointedCard = CardOf(page, Third);

        Assert.Equal(Third, page.Card?.Path);
    }

    [AvaloniaFact]
    public async Task Card_TheOpenProjectInTheFolder_ComesBeforeTheFirstCard()
    {
        var (page, projectFile) = await OpenOnTheFolder([Second, Third], First);

        projectFile.ProjectPath = Third;

        Assert.Same(CardOf(page, Third), page.Card);
    }

    [AvaloniaFact]
    public async Task Card_TheOpenProjectOutsideTheFolder_StaysBeforeTheFirstCard()
    {
        var (page, projectFile) = await OpenOnTheFolder([Second, Third], First);
        page.Projects.Choice.Source = ProjectSource.Recent;
        projectFile.ProjectPath = First;

        page.Projects.Choice.Source = ProjectSource.Folder;

        Assert.Equal(First, page.Card?.Path);
        Assert.True(page.IsCardOpenProject);
    }

    [AvaloniaFact]
    public async Task Card_NoOpenProject_IsTheFirstCardOfTheFolderThatIsNotGone()
    {
        var (page, _) = await OpenOnTheFolder([Gone, Third], First);

        await WaitUntil(() => CardOf(page, Gone).IsMissing);

        Assert.Same(CardOf(page, Third), page.Card);
    }

    [AvaloniaFact]
    public async Task Card_AnEmptyFolder_KeepsTheCardOfBeforeWhileItsProjectIsRecent()
    {
        var provider = CreateWithFolder([], First);
        var page = PageOf(provider);
        page.Open();
        var before = page.Card;
        Assert.Equal(First, before?.Path);

        page.Projects.Choice.Source = ProjectSource.Folder;
        await WaitUntil(() => page.Projects.Choice.EmptyText is not null);
        Assert.Empty(page.Projects.Cards);
        Assert.Same(before, page.Card);

        provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects.Clear());
        page.Projects.Refresh();
        Assert.Null(page.Card);
    }

    [AvaloniaFact]
    public async Task Card_OfBeforeWhoseFileIsGone_DoesNotStay()
    {
        var page = PageOf(CreateWithFolder([], First));
        page.Open();
        page.Card!.Update(null);

        page.Projects.Choice.Source = ProjectSource.Folder;
        await WaitUntil(() => page.Projects.Choice.EmptyText is not null);

        Assert.Null(page.Card);
    }

    [AvaloniaTheory]
    [InlineData("zzz", 0)]
    [InlineData("third", 1)]
    public void Card_ASearchThatHidesTheOpenAndThePointedCard_IsTheOpenProject(string search, int found)
    {
        var provider = Create(First, Second, Third);
        var page = PageOf(provider);
        page.Open();
        FileOf(provider).ProjectPath = First;
        var open = page.Card;
        page.PointedCard = CardOf(page, Second);
        Assert.Equal(Second, page.Card?.Path);

        page.Projects.Choice.SearchText = search;

        Assert.Equal(found, page.Projects.Cards.Count);
        Assert.Same(open, page.Card);
        Assert.True(page.IsCardOpenProject);

        page.Projects.Choice.SearchText = "";
        Assert.Equal(First, page.Card?.Path);
    }

    [AvaloniaFact]
    public void Card_ASearchThatFindsNothingWithNoOpenProject_IsTheCardOfBeforeThePointedOne()
    {
        var page = PageOf(Create(First, Second));
        page.Open();
        page.PointedCard = CardOf(page, Second);

        page.Projects.Choice.SearchText = "zzz";

        Assert.Equal(First, page.Card?.Path);
    }

    [AvaloniaFact]
    public void Open_AfterASearch_EmptiesItBeforeTheCardsAreMade()
    {
        var page = PageOf(Create(First, Second));
        page.Open();
        page.Projects.Choice.SearchText = "first";
        page.ToggleCommand.Execute(null);

        page.Open();

        Assert.Equal("", page.Projects.Choice.SearchText);
        Assert.Equal([First, Second], page.Projects.Cards.Select(card => card.Path));
    }

    private static ProjectCard CardOf(StartPage page, string path) => page.Projects.Cards.Single(card => card.Path == path);

    private async Task<(StartPage Page, ProjectFile File)> OpenOnTheFolder(string[] found, params string[] recentPaths)
    {
        var provider = CreateWithFolder(found, recentPaths);
        var page = PageOf(provider);
        page.Open();
        page.Projects.Choice.Source = ProjectSource.Folder;
        await WaitUntil(() => page.Projects.Cards.Count == found.Length);
        return (page, FileOf(provider));
    }

    private IServiceProvider CreateWithFolder(string[] found, params string[] recentPaths)
    {
        var provider = Create(services => services.AddSingleton(graph => new ProjectsFolder(graph.GetRequiredService<StartPageState>(),
            _ => [.. found.Select(path => new FoundProject(path, DateTime.Now))])), recentPaths);
        provider.GetRequiredService<StartPageState>().ChooseFolder(@"Y:\");
        return provider;
    }

    private static void AssertRaisedCard(List<string?> raised)
    {
        Assert.Contains(nameof(StartPage.Card), raised);
        Assert.Contains(nameof(StartPage.IsCardOpenProject), raised);
        raised.Clear();
    }

    private IServiceProvider Create(params string[] recentPaths) => Create(_ => { }, recentPaths);

    // The files of X: are gone. Each other file is there.
    private IServiceProvider Create(Action<IServiceCollection> replace, params string[] recentPaths)
    {
        var json = JsonSerializer.Serialize(new { RecentProjects = recentPaths.Select(path => new { Path = path }) });
        var settingsPath = temp.File(StartPageSettings.FileName, json);
        return TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath));
            services.AddSingleton(new ProjectCardReader(path => path.StartsWith('X') ? null : new ProjectCardFile(new DateTime(2026, 11, 2), [1])));
            replace(services);
        });
    }

    // A file with one composition.
    private string WriteProject(IServiceProvider provider)
    {
        AddComposition(provider);
        var path = temp.PathOf("show.cmix");
        ProjectSerializer.Save((ProjectModel)provider.GetRequiredService<Project>().ToModel(), path);
        return path;
    }

    private static void AddComposition(IServiceProvider provider) =>
        provider.GetRequiredService<Project>().CompositionManager.Edits.AddItem(typeof(Composition));

    private static IEnumerable<object> CompositionsOf(IServiceProvider provider) =>
        provider.GetRequiredService<Project>().CompositionManager.ManagerData.Items;

    private static StartPage PageOf(IServiceProvider provider) => provider.GetRequiredService<StartPage>();

    private static ProjectFile FileOf(IServiceProvider provider) => provider.GetRequiredService<ProjectFile>();

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
