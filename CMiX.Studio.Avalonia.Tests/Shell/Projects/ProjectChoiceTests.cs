// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class ProjectChoiceTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";

    private static readonly DateTime SavedAt = new(2026, 11, 2, 21, 30, 0, DateTimeKind.Local);

    private readonly TempFolder temp = TempFolder.Create("projectchoice");
    private readonly ManualResetEventSlim drive = new(initialState: true);
    private readonly IServiceProvider provider;
    private readonly ProjectChoice choice;
    private IReadOnlyList<FoundProject> found = [];
    private int changes;

    public ProjectChoiceTests()
    {
        var recent = new[] { First, Second }.Select(path => new { Path = path });
        var settingsPath = temp.File(StartPageSettings.FileName, JsonSerializer.Serialize(new { RecentProjects = recent }));
        provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath));
            services.AddSingleton(new ProjectCardReader(_ => null));
            services.AddSingleton(graph => new ProjectsFolder(graph.GetRequiredService<StartPageState>(), ReadWhenTheDriveAnswers));
        });
        provider.GetRequiredService<RecentProjects>().Attach();
        choice = provider.GetRequiredService<ProjectChoice>();
        choice.Changed += () => changes++;
    }

    public void Dispose()
    {
        drive.Set();
        temp.Dispose();
    }

    [AvaloniaFact]
    public void Refresh_AtTheStart_GivesTheRecentProjectsInTheirOrder()
    {
        choice.Refresh();

        Assert.Equal(ProjectSource.Recent, choice.Source);
        Assert.Equal([First, Second], choice.Paths);
        Assert.Equal(2, choice.Total);
    }

    [AvaloniaFact]
    public async Task Source_Folder_GivesTheProjectsInTheOrderOfTheFolder()
    {
        found = Projects("newest", "middle", "oldest");
        await RefreshFolder();

        choice.Source = ProjectSource.Folder;

        Assert.Equal(found.Select(project => project.Path), choice.Paths);
        Assert.Equal(3, choice.Total);
    }

    [AvaloniaFact]
    public async Task Source_AFolderOf340Projects_GivesTheFirst100AndTheTotal()
    {
        found = ManyProjects();
        await RefreshFolder();

        choice.Source = ProjectSource.Folder;

        Assert.Equal(found.Take(100).Select(project => project.Path), choice.Paths);
        Assert.Equal(340, choice.Total);
        Assert.Same(choice.Paths, choice.Paths);
    }

    [AvaloniaFact]
    public async Task Refresh_AFolderThatDoesNotAnswer_ShowsRecentAtOnceAndTheFolderLater()
    {
        drive.Reset();
        found = Projects("show");

        choice.Refresh();
        Assert.Equal([First, Second], choice.Paths);

        choice.Source = ProjectSource.Folder;
        Assert.Empty(choice.Paths);
        Assert.Equal(0, choice.Total);

        drive.Set();
        await WaitUntil(() => choice.Total == 1);
        Assert.Equal([found[0].Path], choice.Paths);
    }

    [AvaloniaFact]
    public async Task Source_BackToRecentDuringARead_KeepsTheRecentProjects()
    {
        drive.Reset();
        found = Projects("show");
        choice.Refresh();
        choice.Source = ProjectSource.Folder;
        choice.Source = ProjectSource.Recent;
        var changesBefore = changes;

        await EndReadOfFolder();

        Assert.Equal([First, Second], choice.Paths);
        Assert.Equal(changesBefore, changes);
    }

    [AvaloniaFact]
    public async Task Refresh_TheFolderChangesWhileRecentShows_RaisesNoSecondChange()
    {
        found = Projects("show");

        await RefreshFolder();

        Assert.Equal(1, changes);
    }

    [AvaloniaFact]
    public async Task ProjectPath_WhileTheFolderShows_RaisesNoChangeAndRecentHasItLater()
    {
        found = Projects("show");
        await RefreshFolder();
        choice.Source = ProjectSource.Folder;
        var changesBefore = changes;

        provider.GetRequiredService<ProjectFile>().ProjectPath = Second;
        Assert.Equal(changesBefore, changes);
        Assert.Equal([found[0].Path], choice.Paths);

        choice.Source = ProjectSource.Recent;
        Assert.Equal([Second, First], choice.Paths);
    }

    [AvaloniaFact]
    public void ProjectPath_WhileRecentShows_RaisesOneChange()
    {
        choice.Refresh();

        provider.GetRequiredService<ProjectFile>().ProjectPath = Second;

        Assert.Equal(2, changes);
        Assert.Equal([Second, First], choice.Paths);
    }

    [AvaloniaFact]
    public async Task Source_Changed_GivesTheListTheCardsOfTheSource()
    {
        found = ManyProjects();
        var list = provider.GetRequiredService<ProjectList>();
        Assert.Same(choice, list.Choice);
        list.Refresh();
        await WaitUntil(() => provider.GetRequiredService<ProjectsFolder>().Items.Count == found.Count);

        choice.Source = ProjectSource.Folder;
        Assert.Equal(choice.Paths, list.Cards.Select(card => card.Path));
        await WaitUntil(() => list.Cards.All(card => card.IsMissing));

        choice.Source = ProjectSource.Recent;
        Assert.Equal([First, Second], list.Cards.Select(card => card.Path));
    }

    [AvaloniaTheory]
    [InlineData(@"Y:\Shows", false, ProjectSource.Folder)]
    [InlineData(@"Y:\Shows", true, ProjectSource.Recent)]
    [InlineData("", false, ProjectSource.Recent)]
    public void Refresh_TheFirstOne_StartsOnTheFolderOnlyWhenNothingIsRecent(string path, bool hasRecent, ProjectSource expected)
    {
        Folder.ChooseFolder(path);
        if (!hasRecent)
            ClearRecent();

        choice.Refresh();

        Assert.Equal(expected, choice.Source);
    }

    [AvaloniaFact]
    public void Refresh_TheSecondOne_KeepsTheSource()
    {
        choice.Refresh();
        Folder.ChooseFolder(@"Y:\Shows");
        ClearRecent();
        choice.Refresh();
        Assert.Equal(ProjectSource.Recent, choice.Source);

        choice.SelectedSource = ProjectSource.Folder;
        choice.Refresh();
        Assert.Equal(ProjectSource.Folder, choice.Source);
    }

    [AvaloniaFact]
    public void SelectedSource_NullOrAValueOfNoItem_KeepsTheSource()
    {
        choice.SelectedSource = ProjectSource.Folder;

        choice.SelectedSource = null;
        choice.SelectedSource = (ProjectSource)7;

        Assert.Equal(ProjectSource.Folder, choice.Source);
        Assert.Equal(ProjectSource.Folder, choice.SelectedSource);
    }

    [AvaloniaFact]
    public void HasSource_RecentOrAFolder_IsTrueWithOneOfThem()
    {
        choice.Refresh();
        Assert.True(choice.HasSource);

        ClearRecent();
        Assert.False(choice.HasSource);

        var raised = RaisedNames();
        Folder.ChooseFolder(@"Y:\Shows");
        Assert.True(choice.HasSource);
        Assert.Contains(nameof(ProjectChoice.HasSource), raised);
    }

    [AvaloniaFact]
    public async Task EmptyText_EachEmptyList_SaysWhyAndNothingDuringTheRead()
    {
        choice.Refresh();
        Assert.Null(choice.EmptyText);

        choice.Source = ProjectSource.Folder;
        Assert.Equal(ProjectChoiceText.NoFolder, choice.EmptyText);

        drive.Reset();
        var raised = RaisedNames();
        Folder.ChooseFolder(@"Y:\Shows");
        Assert.Null(choice.EmptyText);
        Assert.Contains(nameof(ProjectChoice.EmptyText), raised);

        await EndReadOfFolder();
        Assert.Equal(ProjectChoiceText.EmptyFolder, choice.EmptyText);

        ClearRecent();
        choice.Source = ProjectSource.Recent;
        Assert.Equal(ProjectChoiceText.NothingRecent, choice.EmptyText);
    }

    [AvaloniaFact]
    public async Task Source_Changed_RaisesEachPropertyOfTheView()
    {
        found = ManyProjects();
        await RefreshFolder();
        var raised = RaisedNames();

        choice.Source = ProjectSource.Folder;

        Assert.True(choice.HasMore);
        string[] bound = [nameof(ProjectChoice.SelectedSource), nameof(ProjectChoice.Total), nameof(ProjectChoice.HasMore), nameof(ProjectChoice.EmptyText)];
        Assert.Subset(raised.ToHashSet(), bound.ToHashSet<string?>());
    }

    [AvaloniaFact]
    public async Task Contains_AProjectOfOneOfTheTwoSources_IsTrue()
    {
        found = Projects("show");
        await RefreshFolder();

        Assert.True(choice.Contains(First.ToUpperInvariant()));
        Assert.True(choice.Contains(found[0].Path));
        Assert.False(choice.Contains(@"Y:\other.cmix"));
    }

    [AvaloniaFact]
    public async Task SearchText_OfAFolderOf340Projects_FindsTheProject300()
    {
        found = ManyProjects();
        await RefreshFolder();
        choice.Source = ProjectSource.Folder;
        Assert.DoesNotContain(@"Y:\Shows\show300.cmix", choice.Paths);
        var raised = RaisedNames();

        choice.SearchText = "show300";

        Assert.Equal([@"Y:\Shows\show300.cmix"], choice.Paths);
        Assert.Equal(1, choice.Total);
        Assert.False(choice.HasMore);
        string[] bound = [nameof(ProjectChoice.Total), nameof(ProjectChoice.HasMore), nameof(ProjectChoice.EmptyText)];
        Assert.Subset(raised.ToHashSet(), bound.ToHashSet<string?>());
    }

    [AvaloniaFact]
    public async Task SearchText_ThatFindsMoreThan100Projects_CountsTheOnesItFinds()
    {
        found = [.. ManyProjects(), new FoundProject(@"Y:\Other\opening.cmix", SavedAt)];
        await RefreshFolder();
        choice.Source = ProjectSource.Folder;
        Assert.Equal(341, choice.Total);

        choice.SearchText = "show";

        Assert.Equal(340, choice.Total);
        Assert.Equal(100, choice.Paths.Count);
        Assert.True(choice.HasMore);
    }

    [AvaloniaTheory]
    [InlineData("night dataland")]
    [InlineData("DATALAND Night")]
    [InlineData("berlin")]
    [InlineData("berlin night")]
    public async Task SearchText_WordsOfTheNameOrTheFolder_FindTheProjectInAnyOrder(string search)
    {
        found = [.. Projects("Opening"), new FoundProject(@"Y:\Berlin\Dataland_Night.cmix", SavedAt)];
        await RefreshFolder();
        choice.Source = ProjectSource.Folder;

        choice.SearchText = search;

        Assert.Equal([@"Y:\Berlin\Dataland_Night.cmix"], choice.Paths);
    }

    [AvaloniaTheory]
    [InlineData("cmix")]
    [InlineData("first second")]
    [InlineData("zzz")]
    public void SearchText_ThatFindsNothing_SaysNoMatchAndKeepsTheSource(string search)
    {
        choice.Refresh();

        choice.SearchText = search;

        Assert.Empty(choice.Paths);
        Assert.Equal(ProjectChoiceText.NoMatch, choice.EmptyText);
        Assert.True(choice.HasSource);

        choice.SearchText = "";
        Assert.Equal([First, Second], choice.Paths);
        Assert.Null(choice.EmptyText);
    }

    [AvaloniaFact]
    public void SearchText_APinnedProjectThatDoesNotMatch_IsHidden()
    {
        provider.GetRequiredService<PinnedProjects>().Toggle(Second);
        choice.Refresh();
        Assert.Equal([Second, First], choice.Paths);

        choice.SearchText = "first";
        Assert.Equal([First], choice.Paths);

        choice.SearchText = "second";
        Assert.Equal([Second], choice.Paths);
    }

    [AvaloniaFact]
    public async Task SearchText_AfterAChangeOfTheSource_StaysAndSearchesTheOtherSource()
    {
        found = Projects("first night", "show");
        await RefreshFolder();
        choice.SearchText = "first";

        choice.Source = ProjectSource.Folder;

        Assert.Equal("first", choice.SearchText);
        Assert.Equal([found[0].Path], choice.Paths);
    }

    [AvaloniaFact]
    public async Task EmptyText_ASearchWhileTheFolderIsReadForTheFirstTime_SaysNothing()
    {
        provider.GetRequiredService<PinnedProjects>().Toggle(First);
        Folder.ChooseFolder(@"Y:\Shows");
        drive.Reset();
        found = Projects("show");
        choice.Refresh();
        choice.Source = ProjectSource.Folder;

        choice.SearchText = "zzz";
        Assert.Empty(choice.Paths);
        Assert.Null(choice.EmptyText);

        await EndReadOfFolder();
        Assert.Equal(ProjectChoiceText.NoMatch, choice.EmptyText);

        drive.Reset();
        choice.Refresh();
        Assert.Equal(ProjectChoiceText.NoMatch, choice.EmptyText);
    }

    private StartPageState Folder => provider.GetRequiredService<StartPageState>();

    private void ClearRecent() =>
        provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects.Clear());

    private List<string?> RaisedNames()
    {
        var raised = new List<string?>();
        choice.PropertyChanged += (_, change) => raised.Add(change.PropertyName);
        return raised;
    }

    private IReadOnlyList<FoundProject> ReadWhenTheDriveAnswers(string path)
    {
        drive.Wait();
        return found;
    }

    private async Task RefreshFolder()
    {
        drive.Reset();
        choice.Refresh();
        await EndReadOfFolder();
    }

    private async Task EndReadOfFolder()
    {
        var isRead = false;
        provider.GetRequiredService<ProjectsFolder>().Changed += () => isRead = true;
        drive.Set();
        await WaitUntil(() => isRead);
    }

    private static FoundProject[] ManyProjects() =>
        Projects([.. Enumerable.Range(1, 340).Select(index => $"show{index}")]);

    private static FoundProject[] Projects(params string[] names) =>
        [.. names.Select(name => new FoundProject($@"Y:\Shows\{name}.cmix", SavedAt))];

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
