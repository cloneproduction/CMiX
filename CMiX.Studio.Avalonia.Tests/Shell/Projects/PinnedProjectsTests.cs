// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class PinnedProjectsTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Third = @"Y:\third.cmix";
    private const string InFolder = @"Y:\Shows\show.cmix";

    private readonly TempFolder temp = TempFolder.Create("pinnedprojects");
    private readonly ConcurrentQueue<string> reads = new();
    private readonly IServiceProvider provider;
    private IReadOnlyList<FoundProject> found = [];

    public PinnedProjectsTests()
    {
        var path = temp.PathOf(StartPageSettings.FileName);
        provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(path));
            services.AddSingleton(new ProjectCardReader(Read));
            services.AddSingleton(graph => new ProjectsFolder(graph.GetRequiredService<StartPageState>(), _ => found));
        });
        provider.GetRequiredService<RecentProjects>().Attach();
    }

    private SettingsFile<StartPageSettings> SettingsFile => provider.GetRequiredService<SettingsFile<StartPageSettings>>();
    private PinnedProjects Pinned => provider.GetRequiredService<PinnedProjects>();
    private ProjectList List => provider.GetRequiredService<ProjectList>();
    private IEnumerable<string> CardPaths => List.Cards.Select(card => card.Path);

    public void Dispose() => temp.Dispose();

    [AvaloniaFact]
    public void Toggle_TwoProjects_PutsTheNewPinFirstAndRaisesChangedAfterTheChange()
    {
        var counts = new List<int>();
        Pinned.Changed += () => counts.Add(Pinned.Paths.Count);

        Pinned.Toggle(First);
        Pinned.Toggle(Second);
        Assert.Equal([Second, First], Pinned.Paths);
        Assert.True(Pinned.Contains(First.ToUpperInvariant()));

        Pinned.Toggle(Second.ToUpperInvariant());
        Assert.Equal([First], Pinned.Paths);
        Assert.False(Pinned.Contains(Second));
        Assert.Equal([1, 2, 1], counts);
    }

    [AvaloniaFact]
    public void Paths_AFileEditedByHand_GivesEachPathOnce()
    {
        temp.File(StartPageSettings.FileName, """{ "PinnedProjects": [ null, "", " ", "Y:\\first.cmix", "y:\\FIRST.cmix", "Y:\\second.cmix" ] }""");
        Assert.Equal([First, Second], Pinned.Paths);

        Pinned.Toggle(First);

        Assert.Equal([Second], Pinned.Paths);
    }

    [AvaloniaFact]
    public void Toggle_ANullListInTheFile_MakesTheList()
    {
        temp.File(StartPageSettings.FileName, """{ "PinnedProjects": null }""");
        Assert.Empty(Pinned.Paths);

        Pinned.Toggle(First);

        Assert.Equal([First], Pinned.Paths);
    }

    // Connect in Preferences replaces all the studio settings and saves them. An update of CMiX can know fewer keys or more.
    [AvaloniaFact]
    public void SaveAll_ThenConnectAndALoad_KeepsThePinsTheFolderAndTheUnknownKeys()
    {
        temp.File(StartPageSettings.FileName, """{ "KeyOfANewerStudio": 7 }""");
        SettingsFile.Change(settings => settings.ProjectsFolder = @"Y:\Shows");
        Pinned.Toggle(First);
        Pinned.Toggle(Second);

        provider.GetRequiredService<SettingsSave>().SaveAll();
        new SettingsFile<StudioSettings>(temp.PathOf(StudioSettings.FileName)).Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.6" } });

        var loaded = new SettingsFile<StartPageSettings>(SettingsFile.FilePath);
        Assert.Equal([Second, First], new PinnedProjects(loaded).Paths);
        Assert.Equal(@"Y:\Shows", loaded.Current.ProjectsFolder);
        Assert.True(loaded.Current.ExtensionData!.ContainsKey("KeyOfANewerStudio"));
    }

    [AvaloniaFact]
    public async Task Source_EachOfTheTwo_ShowsThePinnedProjectsFirst()
    {
        Open(First, Second);
        found = [new FoundProject(InFolder, default), new FoundProject(First, default)];
        Pinned.Toggle(First.ToUpperInvariant());
        Pinned.Toggle(Third);
        List.Refresh();
        Assert.Equal([Third, First.ToUpperInvariant(), Second], CardPaths);
        Assert.Equal(3, List.Choice.Total);

        List.Choice.Source = ProjectSource.Folder;
        await WaitUntil(() => List.Choice.Total == 3);

        Assert.Equal([Third, First.ToUpperInvariant(), InFolder], CardPaths);
        Assert.Equal([true, true, false], List.Cards.Select(card => card.IsPinned));
    }

    [AvaloniaFact]
    public async Task Source_AFolderOfMoreThan100Projects_CountsThePinIn100()
    {
        found = [.. Enumerable.Range(1, 100).Select(index => new FoundProject($@"Y:\Shows\{index}.cmix", default))];
        Pinned.Toggle(First);
        List.Refresh();
        List.Choice.Source = ProjectSource.Folder;
        await WaitUntil(() => List.Choice.Total == 101);

        Assert.True(List.Choice.HasMore);
        Assert.Equal(100, List.Cards.Count);
        Assert.Equal(First, List.Cards[0].Path);
    }

    [AvaloniaFact]
    public void HasSource_OnlyAPin_IsTrueAndTheListHasIt()
    {
        List.Refresh();
        Assert.False(List.Choice.HasSource);

        Pinned.Toggle(First);

        Assert.True(List.Choice.HasSource);
        Assert.True(List.Choice.Contains(First.ToUpperInvariant()));
        Assert.Null(List.Choice.EmptyText);
        Assert.Equal([First], CardPaths);
    }

    [AvaloniaFact]
    public void ProjectPath_TwentyNewerProjects_KeepsTheCardOfThePinUntilTheUnpin()
    {
        Open(First);
        List.Refresh();
        var card = List.Cards[0];
        List.TogglePinCommand.Execute(card);

        Open([.. Enumerable.Range(1, RecentProjects.Kept).Select(index => $@"Y:\{index}.cmix")]);
        Assert.DoesNotContain(First, provider.GetRequiredService<RecentProjects>().Paths);
        Assert.Same(card, List.Cards[0]);
        Assert.Equal(RecentProjects.Kept + 1, List.Cards.Count);

        List.TogglePinCommand.Execute(card);
        Assert.DoesNotContain(card, List.Cards);
        Assert.Equal(RecentProjects.Kept, List.Cards.Count);
    }

    [AvaloniaFact]
    public async Task TogglePin_ACardOfTheList_MovesItAndBackAndReadsNoFileAgain()
    {
        Open(First, Second, Third);
        List.Refresh();
        await WaitUntil(() => List.Cards.All(card => card.SavedAt is not null));
        var (third, second, first) = (List.Cards[0], List.Cards[1], List.Cards[2]);

        List.TogglePinCommand.Execute(first);
        Assert.Equal([first, third, second], List.Cards);
        Assert.True(first.IsPinned);

        List.TogglePinCommand.Execute(second);
        Assert.Equal([second, first, third], List.Cards);

        List.TogglePinCommand.Execute(second);
        List.TogglePinCommand.Execute(first);
        Assert.Equal([third, second, first], List.Cards);
        Assert.All(List.Cards, card => Assert.False(card.IsPinned));
        await Task.Delay(100);
        Assert.Equal(3, reads.Count);
    }

    private ProjectCardFile Read(string path)
    {
        reads.Enqueue(path);
        return new ProjectCardFile(new DateTime(2026, 11, 2), null);
    }

    private void Open(params string[] paths)
    {
        foreach (var path in paths)
            provider.GetRequiredService<ProjectFile>().ProjectPath = path;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
