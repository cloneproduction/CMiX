// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Text.Json;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class ProjectListTests : IDisposable
{
    private const string AnyPlace = @"Y:\place.cmix";

    private static readonly ProjectCardFile AnyFile = new(new DateTime(2026, 11, 2), [1]);

    private readonly TempFolder temp = TempFolder.Create("projectlist");
    private readonly TaskCompletionSource<ProjectCardFile?> deadDrive = new();
    private readonly ConcurrentQueue<string> reads = new();

    public void Dispose()
    {
        deadDrive.TrySetResult(null);
        temp.Dispose();
    }

    [AvaloniaFact]
    public async Task Refresh_AFileThatIsGoneAndComesBack_ShowsItMissingThenAgain()
    {
        var path = temp.PathOf("show.cmix");
        var list = ListOf(CreateAttached(new ProjectCardReader(), path));

        list.Refresh();
        var card = Assert.Single(list.Cards);
        Assert.False(card.IsMissing);
        await WaitUntil(() => card.IsMissing);
        Assert.Null(card.SavedAt);

        ProjectArchive.WriteWithPicture(path, "{}", [1, 2, 3]);
        list.Refresh();
        await WaitUntil(() => !card.IsMissing);

        Assert.Same(card, Assert.Single(list.Cards));
        Assert.Equal([1, 2, 3], card.Picture!);
        Assert.Equal(File.GetLastWriteTime(path), card.SavedAt);
    }

    [AvaloniaFact]
    public async Task Refresh_FiveCardsOfADeadDrive_ShowsTheirNamesAndReadsTheOtherDrive()
    {
        var dead = Enumerable.Range(1, 5).Select(index => $@"\\server\shows\tour\dead{index}.cmix");
        var list = ListOf(CreateAttached(new ProjectCardReader(ReadOrWait), [.. dead, @"Y:\live.cmix"]));

        list.Refresh();
        Assert.Equal(["dead1", "dead2", "dead3", "dead4", "dead5", "live"], list.Cards.Select(card => card.Name));
        Assert.Equal(@"\\server\shows\tour", list.Cards[0].Folder);
        await WaitUntil(() => list.Cards[5].SavedAt is not null);

        await WaitUntil(() => DeadReads() == ProjectCardReader.ReadsPerDrive);
        Assert.All(list.Cards.Take(5), card => Assert.Null(card.SavedAt));

        deadDrive.SetResult(AnyFile);
        await WaitUntil(() => list.Cards.All(card => card.SavedAt is not null));
        Assert.Equal(5, DeadReads());
    }

    [AvaloniaFact]
    public async Task Refresh_TwoTimesDuringARead_ReadsTheFileOnce()
    {
        var list = ListOf(CreateAttached(new ProjectCardReader(ReadOrWait), @"X:\dead.cmix"));

        list.Refresh();
        list.Refresh();
        deadDrive.SetResult(AnyFile);
        await WaitUntil(() => list.Cards[0].SavedAt is not null);
        Assert.Single(reads);

        list.Refresh();
        await WaitUntil(() => reads.Count == 2);
    }

    // The handler runs between the start of the first read and the rest of Refresh, and it goes on when this read ended.
    [AvaloniaFact]
    public async Task Refresh_ANewCardWhoseReadEndsAtOnce_ReadsItsFileOneTime()
    {
        using var allPlaces = new Barrier(ProjectCardReader.ReadsPerDrive);
        var reader = new ProjectCardReader(path =>
        {
            if (path == AnyPlace)
                allPlaces.SignalAndWait();
            return ReadOrWait(path);
        });
        var list = ListOf(CreateAttached(reader, @"Y:\first.cmix"));
        list.Choice.Changed += () =>
        {
            var frame = new DispatcherFrame { Continue = list.Cards[0].SavedAt is null };
            list.Changed += () => frame.Continue = list.Cards[0].SavedAt is null;
            Dispatcher.UIThread.PushFrame(frame);
        };

        list.Refresh();
        // These reads take each place of the drive at the same time, so a second read of the card ended before them.
        await Task.WhenAll(Enumerable.Range(0, ProjectCardReader.ReadsPerDrive).Select(_ => reader.ReadAsync(AnyPlace)));

        Assert.NotNull(list.Cards[0].SavedAt);
        Assert.Single(reads, path => path != AnyPlace);
    }

    [AvaloniaFact]
    public async Task Refresh_ACardThatLeavesDuringItsRead_ChangesNothing()
    {
        var provider = CreateAttached(new ProjectCardReader(ReadOrWait), @"X:\dead.cmix");
        var list = ListOf(provider);
        list.Refresh();
        var card = Assert.Single(list.Cards);
        await WaitUntil(() => DeadReads() == 1);
        var changes = 0;
        card.PropertyChanged += (_, _) => changes++;

        provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects.Clear());
        list.Refresh();
        Assert.Empty(list.Cards);
        deadDrive.SetResult(AnyFile);
        await Task.Delay(100);

        Assert.Equal(0, changes);
        Assert.Empty(list.Cards);
    }

    [AvaloniaFact]
    public async Task Refresh_AfterASaveWithANewPicture_ShowsTheNewPictureOnTheUiThread()
    {
        var path = temp.PathOf("show.cmix");
        ProjectArchive.WriteWithPicture(path, "{}", [1]);
        var list = ListOf(CreateAttached(new ProjectCardReader(), path));
        list.Refresh();
        var card = list.Cards[0];
        await WaitUntil(() => card.Picture is not null);
        var isOnUiThread = new List<bool>();
        card.PropertyChanged += (_, _) => isOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

        ProjectArchive.WriteWithPicture(path, "{}", [2]);
        list.Refresh();
        await WaitUntil(() => card.Picture![0] == 2);

        Assert.Same(card, list.Cards[0]);
        Assert.NotEmpty(isOnUiThread);
        Assert.All(isOnUiThread, Assert.True);
    }

    [AvaloniaFact]
    public async Task Refresh_ABrokenFile_ShowsNoPictureAndWritesNothingInTheLog()
    {
        var provider = CreateAttached(new ProjectCardReader(), temp.File("broken.cmix", "PK and no more"));
        var list = ListOf(provider);

        list.Refresh();
        await WaitUntil(() => list.Cards[0].SavedAt is not null);

        Assert.False(list.Cards[0].IsMissing);
        Assert.Null(list.Cards[0].Picture);
        Assert.Empty(provider.GetRequiredService<Log>().All);
    }

    [AvaloniaFact]
    public async Task Refresh_EntriesEditedByHand_ShowsOneCardForEachPath()
    {
        var provider = CreateAttached(new ProjectCardReader(), null, "", " ", "a\0b.cmix", @"Y:\live.cmix", @"y:\LIVE.cmix");
        provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects.Insert(0, null!));
        var list = ListOf(provider);

        list.Refresh();

        Assert.Equal(["a\0b.cmix", @"Y:\live.cmix"], list.Cards.Select(card => card.Path));
        await WaitUntil(() => list.Cards[0].IsMissing);
    }

    [AvaloniaFact]
    public async Task ProjectPath_AProjectOfTheList_MovesItsCardToTheTopAndReadsNoFileAgain()
    {
        var provider = CreateAttached(new ProjectCardReader(ReadOrWait), @"Y:\first.cmix", @"Y:\second.cmix");
        var list = ListOf(provider);
        list.Refresh();
        await WaitUntil(() => list.Cards.All(card => card.SavedAt is not null));
        var (first, second) = (list.Cards[0], list.Cards[1]);

        provider.GetRequiredService<ProjectFile>().ProjectPath = @"Y:\second.cmix";
        Assert.Equal([second, first], list.Cards);

        provider.GetRequiredService<ProjectFile>().ProjectPath = @"Y:\third.cmix";
        Assert.Equal(["third", "second", "first"], list.Cards.Select(card => card.Name));
        await WaitUntil(() => list.Cards[0].SavedAt is not null);
        Assert.Equal(3, reads.Count);
    }

    [AvaloniaFact]
    public void RemoveFromList_APinnedProject_RemovesItOnceAndKeepsItsFile()
    {
        var second = temp.File("second.cmix", "");
        var provider = CreateAttached(new ProjectCardReader(), @"Y:\first.cmix", second, @"Y:\third.cmix");
        var pinned = provider.GetRequiredService<PinnedProjects>();
        pinned.Toggle(second.ToUpperInvariant());
        var list = ListOf(provider);
        list.Refresh();
        var orders = new List<string> { NamesOf(list) };
        list.Changed += () => orders.Add(NamesOf(list));

        list.RemoveFromListCommand.Execute(list.Cards[0]);

        Assert.Equal(["SECOND first third", "first third"], orders.Distinct());
        Assert.Equal([@"Y:\first.cmix", @"Y:\third.cmix"], provider.GetRequiredService<RecentProjects>().Paths);
        Assert.Empty(pinned.Paths);
        Assert.True(File.Exists(second));
    }

    [AvaloniaFact]
    public void RemoveFromList_ANullListInTheFile_RemovesThePin()
    {
        var provider = CreateAttached(new ProjectCardReader());
        provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects = null!);
        provider.GetRequiredService<PinnedProjects>().Toggle(@"Y:\first.cmix");
        var list = ListOf(provider);
        list.Refresh();

        list.RemoveFromListCommand.Execute(list.Cards[0]);

        Assert.Empty(list.Cards);
    }

    [AvaloniaFact]
    public void RemoveFromListCommand_TheTwoSources_RunsInRecentOnly()
    {
        var list = ListOf(CreateAttached(new ProjectCardReader(), @"Y:\first.cmix"));
        list.Refresh();
        var card = list.Cards[0];
        Assert.True(list.RemoveFromListCommand.CanExecute(card));

        list.Choice.Source = ProjectSource.Folder;

        Assert.False(list.RemoveFromListCommand.CanExecute(card));
    }

    private static string NamesOf(ProjectList list) => string.Join(' ', list.Cards.Select(card => card.Name.Replace(".CMIX", "")));

    // The files of Y: are there. Each other drive waits for deadDrive.
    private ProjectCardFile? ReadOrWait(string path)
    {
        reads.Enqueue(path);
        return path.StartsWith('Y') ? AnyFile : deadDrive.Task.GetAwaiter().GetResult();
    }

    private int DeadReads() => reads.Count(path => !path.StartsWith('Y'));

    private IServiceProvider CreateAttached(ProjectCardReader reader, params string?[] paths)
    {
        var json = JsonSerializer.Serialize(new { RecentProjects = paths.Select(path => new { Path = path }) });
        var settingsPath = temp.File(StartPageSettings.FileName, json);
        var provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath));
            services.AddSingleton(reader);
        });
        provider.GetRequiredService<RecentProjects>().Attach();
        return provider;
    }

    private static ProjectList ListOf(IServiceProvider provider) => provider.GetRequiredService<ProjectList>();

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
