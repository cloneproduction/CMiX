// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class RecentProjectsTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("recentprojects");
    private readonly FixedClock clock = new();

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_TheSameFileInOtherLetterCases_KeepsItOnceAtTheTopWithTheNewTime()
    {
        var first = WriteProject("first.cmix");
        var second = WriteProject("second.cmix");
        var (projectFile, recent) = ShowStudio(null);
        await projectFile.OpenProjectFromPath(first);
        await projectFile.OpenProjectFromPath(second);
        clock.Now += TimeSpan.FromHours(1);

        await projectFile.OpenProjectFromPath(first);
        Assert.Equal([first, second], PathsOf(recent));
        Assert.Equal(clock.Now, recent.Items[0].OpenedAt);
        clock.Now += TimeSpan.FromHours(1);

        await projectFile.OpenProjectFromPath(first.ToUpperInvariant());
        Assert.Equal([first.ToUpperInvariant(), second], PathsOf(recent));
        Assert.Equal(clock.Now, recent.Items[0].OpenedAt);
    }

    [AvaloniaFact]
    public async Task SaveAsProject_AnOpenProject_PutsTheNewFileAtTheTopAndKeepsTheOldOne()
    {
        var first = WriteProject("first.cmix");
        var copy = temp.PathOf("copy.cmix");
        var (projectFile, recent) = ShowStudio(copy);
        await projectFile.OpenProjectFromPath(first);

        await projectFile.SaveAsProjectCommand.ExecuteAsync(null);

        Assert.True(File.Exists(copy));
        Assert.Equal([copy, first], PathsOf(recent));
    }

    [AvaloniaFact]
    public async Task ProjectFile_AProjectWithNoPath_AddsNothing()
    {
        var first = WriteProject("first.cmix");
        var recovered = WriteProject("recovered.cmix");
        var (projectFile, recent) = ShowStudio(null);
        await projectFile.OpenProjectFromPath(first);
        var raised = 0;
        recent.Changed += () => raised++;

        await projectFile.NewProjectCommand.ExecuteAsync(null);
        Assert.Null(projectFile.ProjectPath);
        await projectFile.RecoverProjectFromPath(recovered);
        Assert.True(projectFile.HasUnsavedChanges);
        projectFile.ClearPath();
        projectFile.ProjectPath = "";

        Assert.Equal([first], PathsOf(recent));
        Assert.Equal(0, raised);
    }

    [AvaloniaFact]
    public void ProjectPath_MoreProjectsThanKept_KeepsTheNewest()
    {
        var provider = CreateAttached("{}");

        for (var index = 0; index <= RecentProjects.Kept; index++)
            Open(provider, temp.PathOf($"{index}.cmix"));

        var expected = Enumerable.Range(1, 20).Reverse().Select(index => temp.PathOf($"{index}.cmix"));
        Assert.Equal(expected, PathsOf(RecentOf(provider)));
    }

    [AvaloniaFact]
    public void ProjectPath_APathWithDots_KeepsTheFullPath()
    {
        var provider = CreateAttached("{}");

        Open(provider, temp.PathOf(Path.Combine("folder", "..", "first.cmix")));

        Assert.Equal([temp.PathOf("first.cmix")], PathsOf(RecentOf(provider)));
    }

    [AvaloniaFact]
    public void ProjectPath_ANewProject_RaisesChangedAfterTheListHasIt()
    {
        var provider = CreateAttached("{}");
        var recent = RecentOf(provider);
        var counts = new List<int>();
        recent.Changed += () => counts.Add(recent.Items.Count);

        Open(provider, temp.PathOf("first.cmix"));
        Open(provider, temp.PathOf("second.cmix"));

        Assert.Equal([1, 2], counts);
    }

    [AvaloniaFact]
    public void ProjectPath_ANullListInTheFile_MakesTheList()
    {
        var provider = CreateAttached("{ \"RecentProjects\": null }");
        Assert.Empty(RecentOf(provider).Items);

        Open(provider, temp.PathOf("first.cmix"));

        Assert.Equal([temp.PathOf("first.cmix")], PathsOf(RecentOf(provider)));
    }

    [AvaloniaFact]
    public void ProjectPath_EntriesEditedByHand_DoesNotThrow()
    {
        var provider = CreateAttached("{ \"RecentProjects\": [ null, { \"Path\": null }, { \"Path\": \"\" }, { \"Path\": \"a\\u0000b\" } ] }");

        Open(provider, temp.PathOf("first.cmix"));

        Assert.Equal(temp.PathOf("first.cmix"), RecentOf(provider).Items[0].Path);
        Assert.Equal(5, RecentOf(provider).Items.Count);
    }

    [AvaloniaFact]
    public void SaveAll_TheDiskRefusesTheWrite_KeepsTheListForTheNextSave()
    {
        var provider = CreateAttached("{}");
        var save = provider.GetRequiredService<SettingsSave>();
        var file = provider.GetRequiredService<SettingsFile<StartPageSettings>>();
        Open(provider, temp.PathOf("first.cmix"));

        // A lock on the temporary file stands for a disk that refuses the write.
        using (File.Open(file.FilePath + ".tmp", FileMode.OpenOrCreate, FileAccess.Read, FileShare.None))
            save.SaveAll();

        Assert.StartsWith(StartPageSettings.FileName + " is not saved", Assert.Single(provider.GetRequiredService<Log>().All).Text);
        Assert.Equal("{}", File.ReadAllText(file.FilePath));
        Assert.Equal([temp.PathOf("first.cmix")], PathsOf(RecentOf(provider)));

        save.SaveAll();

        var saved = new SettingsFile<StartPageSettings>(file.FilePath).Load();
        Assert.Equal(temp.PathOf("first.cmix"), Assert.Single(saved.RecentProjects).Path);
    }

    private string WriteProject(string name)
    {
        var path = temp.PathOf(name);
        ProjectFixtures.WriteProjectWithTextures(path);
        return path;
    }

    // The start of the Studio attaches the list. The save dialog gives savePath.
    private (ProjectFile ProjectFile, RecentProjects Recent) ShowStudio(string? savePath)
    {
        var (provider, _, viewModel) = windows.ShowMainWindow(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IDialogService>(_ => new DialogService(new FakeFileDialogManager(savePath)));
        });
        return (viewModel.ProjectFile, RecentOf(provider));
    }

    private IServiceProvider CreateAttached(string json)
    {
        var path = temp.File(StartPageSettings.FileName, json);
        var provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(path)));
        RecentOf(provider).Attach();
        return provider;
    }

    private static void Open(IServiceProvider provider, string path) =>
        provider.GetRequiredService<ProjectFile>().ProjectPath = path;

    private static RecentProjects RecentOf(IServiceProvider provider) => provider.GetRequiredService<RecentProjects>();

    private static IEnumerable<string> PathsOf(RecentProjects recent) => recent.Items.Select(project => project.Path);

    private sealed class FixedClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 20, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
