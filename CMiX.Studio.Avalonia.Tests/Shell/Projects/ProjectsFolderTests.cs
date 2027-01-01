// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Security.AccessControl;
using System.Security.Principal;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class ProjectsFolderTests : IDisposable
{
    private const string Dead = @"X:\Dead";
    private const string Live = @"Y:\Live";

    private static readonly DateTime SavedAt = new(2026, 11, 2, 21, 30, 0, DateTimeKind.Local);

    private readonly TempFolder temp = TempFolder.Create("projectsfolder");
    private readonly ManualResetEventSlim deadDrive = new();
    private readonly ConcurrentQueue<string> reads = new();
    private readonly StartPageState state;
    private int endedReads;
    private int changes;

    public ProjectsFolderTests() =>
        state = new StartPageState(new SettingsFile<StartPageSettings>(temp.PathOf(StartPageSettings.FileName)));

    public void Dispose()
    {
        deadDrive.Set();
        temp.Dispose();
    }

    [AvaloniaFact]
    public async Task Refresh_ProjectsInTheFolderAndItsSubfolders_GivesTheNewestFirstWithTheirTimes()
    {
        var oldest = Project("oldest.cmix", 0);
        var newest = Project(@"tour\2026\newest.cmix", 2);
        var middle = Project(@"tour\middle.cmix", 1);
        temp.File(@"shows\notes.txt");

        var folder = await RefreshedFolder();

        Assert.Equal([newest, middle, oldest], folder.Items);
    }

    [AvaloniaFact]
    public async Task Refresh_CopiesOfAutoSave_GivesOnlyTheProject()
    {
        var project = Project("show.cmix", 0);
        Project("show_autosave.cmix", 1);
        Project("1234_crash.cmix", 2);
        Project(@"tour\Quit.cmix", 3);

        var folder = await RefreshedFolder();

        Assert.Equal([project], folder.Items);
    }

    [AvaloniaFact]
    public async Task Refresh_ASubfolderThatCannotBeRead_GivesTheOtherProjects()
    {
        var project = Project("show.cmix", 0);
        Project(@"closed\hidden.cmix", 1);
        var closed = new DirectoryInfo(temp.PathOf(@"shows\closed"));
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        var security = closed.GetAccessControl();
        security.AddAccessRule(rule);
        closed.SetAccessControl(security);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => closed.GetFiles());

            var folder = await RefreshedFolder();

            Assert.Equal([project], folder.Items);
        }
        finally
        {
            security.RemoveAccessRule(rule);
            closed.SetAccessControl(security);
        }
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("gone")]
    public async Task Refresh_NoFolderOrAFolderThatDoesNotExist_GivesNoProject(string name)
    {
        state.ChooseFolder(name == "gone" ? temp.PathOf(name) : name);
        var folder = Watched(new ProjectsFolder(state));

        folder.Refresh();
        await WaitUntil(() => changes == 1);

        Assert.Empty(folder.Items);
    }

    [AvaloniaFact]
    public async Task Refresh_AnErrorOfTheDisk_GivesNoProjectAndReadsAgainLater()
    {
        // A file in the place of the folder gives an IOException.
        var path = temp.File("shows");
        var folder = await RefreshedFolder();
        Assert.Empty(folder.Items);

        File.Delete(path);
        var project = Project("show.cmix", 0);
        folder.Refresh();
        await WaitUntil(() => changes == 2);

        Assert.Equal([project], folder.Items);
    }

    [AvaloniaFact]
    public async Task Refresh_ADriveThatDoesNotAnswer_ReturnsAtOnceAndGivesTheProjectsLater()
    {
        var folder = FolderOf(Dead);
        var isOnUiThread = new List<bool>();
        folder.Changed += () => isOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

        folder.Refresh();
        await WaitUntil(() => reads.Count == 1);
        Assert.Empty(folder.Items);
        Assert.Equal(0, changes);

        deadDrive.Set();
        await WaitUntil(() => changes == 1);

        Assert.Equal([In(Dead)], folder.Items);
        Assert.Equal([true], isOnUiThread);
    }

    [AvaloniaFact]
    public async Task Refresh_AnyFolder_ReadsOnAThreadOutsideThePool()
    {
        state.ChooseFolder(Live);
        bool? isPoolThread = null;
        var folder = Watched(new ProjectsFolder(state, path =>
        {
            isPoolThread = Thread.CurrentThread.IsThreadPoolThread;
            return ReadOrWait(path);
        }));

        folder.Refresh();
        await WaitUntil(() => changes == 1);

        Assert.False(isPoolThread);
    }

    [AvaloniaFact]
    public async Task Refresh_TwoTimesDuringARead_ReadsOnceMore()
    {
        var folder = FolderOf(Dead);
        folder.Refresh();
        await WaitUntil(() => reads.Count == 1);

        folder.Refresh();
        folder.Refresh();
        await Task.Delay(100);
        Assert.Single(reads);

        deadDrive.Set();
        await WaitUntil(() => changes == 2);
        await Task.Delay(100);

        Assert.Equal([Dead, Dead], reads);
        Assert.Equal(2, changes);
    }

    [AvaloniaFact]
    public async Task Refresh_WithItems_KeepsThemUntilTheNewOnesAreThere()
    {
        var folder = FolderOf(Dead);
        deadDrive.Set();
        folder.Refresh();
        await WaitUntil(() => folder.Items.Count == 1);
        var items = folder.Items;

        deadDrive.Reset();
        folder.Refresh();
        await WaitUntil(() => reads.Count == 2);
        Assert.Same(items, folder.Items);

        deadDrive.Set();
        await WaitUntil(() => changes == 2);
        Assert.NotSame(items, folder.Items);
    }

    [AvaloniaFact]
    public async Task ChooseFolder_DuringAReadThatHangs_ReadsTheNewFolderAndDropsTheOldResult()
    {
        var folder = FolderOf(Dead);
        folder.Refresh();
        folder.Refresh();
        await WaitUntil(() => reads.Count == 1);

        state.ChooseFolder(Live);
        await WaitUntil(() => folder.Items.Count == 1);
        Assert.Equal([In(Live)], folder.Items);
        var changesBefore = changes;

        deadDrive.Set();
        await WaitUntil(() => endedReads == 2);
        await Task.Delay(100);

        Assert.Equal([In(Live)], folder.Items);
        Assert.Equal(changesBefore, changes);
        Assert.Equal([Dead, Live], reads);
    }

    [AvaloniaFact]
    public async Task ChooseFolder_WithItems_RemovesThemAtOnce()
    {
        var folder = FolderOf(Live);
        folder.Refresh();
        await WaitUntil(() => folder.Items.Count == 1);

        state.ChooseFolder(Dead);

        Assert.Empty(folder.Items);
        Assert.Equal(2, changes);
    }

    [AvaloniaFact]
    public async Task IsReading_ANewFolder_IsTrueAtTheFirstChangeAndFalseAtTheLast()
    {
        var folder = FolderOf(Live);
        var atChanges = new List<bool>();
        folder.Changed += () => atChanges.Add(folder.IsReading);
        Assert.False(folder.IsReading);

        folder.Refresh();
        Assert.True(folder.IsReading);
        await WaitUntil(() => changes == 1);
        state.ChooseFolder(Dead);
        deadDrive.Set();
        await WaitUntil(() => changes == 3);

        Assert.Equal([false, true, false], atChanges);
    }

    [AvaloniaFact]
    public void IsReading_ANewFolderWhoseReadEndsAtOnce_IsTrueAtTheFirstChangeAndFalseAtTheLast()
    {
        var folder = FolderThatAnswersAtOnce();
        var atChanges = new List<bool>();
        folder.Changed += () => atChanges.Add(folder.IsReading);

        folder.Refresh();
        Assert.True(folder.IsReading);
        Dispatcher.UIThread.RunJobs();
        state.ChooseFolder(Dead);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([false, true, false], atChanges);
        Assert.Equal([In(Dead)], folder.Items);
    }

    [AvaloniaFact]
    public void Refresh_TwoTimesWhenEachReadEndsAtOnce_ReadsOnceMore()
    {
        var folder = FolderThatAnswersAtOnce();
        var atChanges = new List<bool>();
        folder.Changed += () => atChanges.Add(folder.IsReading);

        folder.Refresh();
        folder.Refresh();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([true, false], atChanges);
        Assert.Equal([Live, Live], reads);
    }

    [AvaloniaFact]
    public async Task IsReading_ARefreshDuringARead_StaysTrueBetweenTheTwoReads()
    {
        var folder = FolderOf(Dead);
        var atChanges = new List<bool>();
        folder.Changed += () => atChanges.Add(folder.IsReading);

        folder.Refresh();
        folder.Refresh();
        deadDrive.Set();
        await WaitUntil(() => changes == 2);

        Assert.Equal([true, false], atChanges);
    }

    [AvaloniaFact]
    public async Task ChooseFolder_BeforeTheFirstRefresh_ReadsNothing()
    {
        FolderOf(Live);

        state.ChooseFolder(Dead);
        await Task.Delay(100);

        Assert.Empty(reads);
        Assert.Equal(0, changes);
    }

    [AvaloniaFact]
    public void Provider_TheStudio_GivesOneProjectsFolder()
    {
        var provider = TestServiceProviderFactory.Create();

        Assert.Same(provider.GetRequiredService<ProjectsFolder>(), provider.GetRequiredService<ProjectsFolder>());
    }

    private FoundProject Project(string name, int hours)
    {
        var path = temp.File(Path.Combine("shows", name));
        File.SetLastWriteTime(path, SavedAt.AddHours(hours));
        return new FoundProject(path, SavedAt.AddHours(hours));
    }

    private async Task<ProjectsFolder> RefreshedFolder()
    {
        state.ChooseFolder(temp.PathOf("shows"));
        var folder = Watched(new ProjectsFolder(state));
        folder.Refresh();
        await WaitUntil(() => changes == 1);
        return folder;
    }

    private ProjectsFolder FolderOf(string path)
    {
        state.ChooseFolder(path);
        return Watched(new ProjectsFolder(state, ReadOrWait));
    }

    private ProjectsFolder FolderThatAnswersAtOnce()
    {
        state.ChooseFolder(Live);
        deadDrive.Set();
        return new ProjectsFolder(state, path => Task.FromResult(ReadOrWait(path)));
    }

    private ProjectsFolder Watched(ProjectsFolder folder)
    {
        folder.Changed += () => changes++;
        return folder;
    }

    // The folder Live answers at once. The folder Dead waits for deadDrive.
    private IReadOnlyList<FoundProject> ReadOrWait(string path)
    {
        reads.Enqueue(path);
        if (path == Dead)
            deadDrive.Wait();
        Interlocked.Increment(ref endedReads);
        return [In(path)];
    }

    private static FoundProject In(string folder) => new(Path.Combine(folder, "show.cmix"), SavedAt);

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
