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
