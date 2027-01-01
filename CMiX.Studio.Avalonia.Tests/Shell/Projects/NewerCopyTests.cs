// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The copies are in the temp folder of the provider, so no test reads the folder of the user.
public class NewerCopyTests : IDisposable
{
    private static readonly DateTime QuitAt = new(2026, 11, 2, 21, 30, 0, DateTimeKind.Local);

    private readonly TempFolder temp = TempFolder.Create("newercopy");
    private readonly ManualResetEventSlim deadDrive = new();
    private IServiceProvider? provider;

    public void Dispose()
    {
        deadDrive.Set();
        provider?.GetRequiredService<TempFolder>().Dispose();
        temp.Dispose();
    }

    private ProjectFile ProjectFile => provider!.GetRequiredService<ProjectFile>();
    private StartPage Page => provider!.GetRequiredService<StartPage>();

    [AvaloniaFact]
    public async Task ReadAsync_AfterAKill_ShowsTheNameAndTheTimeOfTheCopy()
    {
        Create();
        Copy("quit.cmix", 0);
        var copy = Copy("Dataland_Night_autosave.cmix", 5);

        var newerCopy = await ReadAsync();

        Assert.True(newerCopy.IsShown);
        Assert.Equal(copy, newerCopy.Copy);
        Assert.Equal("Dataland_Night", newerCopy.Name);
        Assert.Equal(QuitAt.AddMinutes(5), newerCopy.SavedAt);
    }

    [AvaloniaTheory]
    [InlineData("28624_autosave.cmix", null)]
    [InlineData("28624_crash.cmix", null)]
    [InlineData("2027_autosave.cmix", "2027")]
    [InlineData("2027b_autosave.cmix", "2027b")]
    public async Task Name_ANameOfDigitsOnly_IsNullWhenNoRecentProjectHasIt(string copy, string? name)
    {
        Create(Project("2027.cmix", 0));
        Copy(copy, 5);

        var newerCopy = await ReadAsync();

        Assert.True(newerCopy.IsShown);
        Assert.Equal(name, newerCopy.Name);
        Assert.Equal(QuitAt.AddMinutes(5), newerCopy.SavedAt);
    }

    // The close with Don't Save writes the last session too.
    [AvaloniaTheory]
    [InlineData("Show_autosave.cmix")]
    [InlineData("Show_crash.cmix")]
    public async Task ReadAsync_ANormalCloseAfterTheCopy_ShowsNothing(string name)
    {
        Create();
        Copy(name, -5);
        Copy("quit.cmix", 0);

        Assert.False((await ReadAsync()).IsShown);
    }

    [AvaloniaFact]
    public async Task ReadAsync_TheCopyOfASecondStudio_NamesIt()
    {
        Create(Project("Show.cmix", 3));
        Copy("quit.cmix", 0);
        Copy("Show_autosave.cmix", 2);
        Copy("Other_autosave.cmix", 4);

        Assert.Equal("Other", (await ReadAsync()).Name);
    }

    [AvaloniaTheory]
    [InlineData(6, false)]
    [InlineData(5, false)]
    [InlineData(4, true)]
    public async Task ReadAsync_AProjectOfTheSameName_ShowsOnlyACopyThatIsNewer(int savedAt, bool isShown)
    {
        Create(Project("SHOW.cmix", savedAt));
        Copy("quit.cmix", 0);
        Copy("Show_autosave.cmix", 5);

        Assert.Equal(isShown, (await ReadAsync()).IsShown);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadAsync_TwoProjectsOfTheSameName_ComparesWithTheOneOpenedLast(bool isOlderOpenedLast)
    {
        var (older, newer) = (Project(@"a\Show.cmix", 1), Project(@"b\Show.cmix", 9));
        string[] recent = isOlderOpenedLast ? [older, newer] : [newer, older];
        Create(recent);
        Copy("Show_autosave.cmix", 5);

        Assert.Equal(isOlderOpenedLast, (await ReadAsync()).IsShown);
    }

    [AvaloniaTheory]
    [InlineData(5, true)]
    [InlineData(-5, false)]
    public async Task ReadAsync_TheFileOfTheProjectIsGone_ComparesWithTheLastSessionOnly(int savedAt, bool isShown)
    {
        Create(temp.PathOf("Show.cmix"));
        Copy("quit.cmix", 0);
        Copy("Show_autosave.cmix", savedAt);

        Assert.Equal(isShown, (await ReadAsync()).IsShown);
    }

    [AvaloniaFact]
    public async Task ReadAsync_NoFolderOfCopies_ShowsNothing()
    {
        Create();

        Assert.False((await ReadAsync()).IsShown);
    }

    [AvaloniaFact]
    public async Task ReadAsync_ADriveThatDoesNotAnswer_ReturnsAtOnceAndReadsOutsideThePool()
    {
        Create();
        bool? isPoolThread = null;
        var newerCopy = new NewerCopy(ProjectFile, provider!.GetRequiredService<RecentProjects>(), _ =>
        {
            isPoolThread = Thread.CurrentThread.IsThreadPoolThread;
            deadDrive.Wait();
            return new FoundProject("Show_autosave.cmix", QuitAt);
        });

        var reading = newerCopy.ReadAsync();
        Assert.False(reading.IsCompleted);
        Assert.False(newerCopy.IsShown);

        deadDrive.Set();
        await reading;
        Assert.True(newerCopy.IsShown);
        Assert.False(isPoolThread);
    }

    // The end of the read comes back through the UI thread, so the project of the same turn opens during the read.
    [AvaloniaFact]
    public async Task ReadAsync_AProjectThatOpensDuringTheRead_ShowsNothing()
    {
        Create();
        Copy("Show_autosave.cmix", 5);
        var newerCopy = provider!.GetRequiredService<NewerCopy>();

        var reading = newerCopy.ReadAsync();
        ProjectFile.ClearProject();
        await reading;

        Assert.False(newerCopy.IsShown);
    }

    [AvaloniaFact]
    public async Task Open_ThePageAgainAfterAnAutoSaveOfThisSession_ShowsNothing()
    {
        Create();
        Copy("quit.cmix", 0);
        var newerCopy = await ReadAsync();
        Page.Open();
        Page.ToggleCommand.Execute(null);

        await provider!.GetRequiredService<AutoSave>().TickAsync();
        Assert.NotNull(provider!.GetRequiredService<ProjectCopies>().FindNewestCopy());
        Page.Open();

        Assert.False(newerCopy.IsShown);
    }

    // Load from Engine ends with ClearPath.
    [AvaloniaTheory]
    [InlineData("New")]
    [InlineData("Load from Engine")]
    [InlineData("Open")]
    public async Task Replaced_ByAnotherProject_HidesTheBoxAndRaisesPropertyChanged(string action)
    {
        Create();
        Copy("Show_autosave.cmix", 5);
        var newerCopy = await ReadAsync();
        var raised = 0;
        newerCopy.PropertyChanged += (_, _) => raised++;

        switch (action)
        {
            case "New":
                ProjectFile.ClearProject();
                break;
            case "Load from Engine":
                ProjectFile.ClearPath();
                break;
            default:
                await ProjectFile.OpenProjectFromPath(Project("next.cmix", 0));
                break;
        }

        Assert.False(newerCopy.IsShown);
        Assert.Null(newerCopy.Name);
        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public async Task RecoverCopyCommand_CancelThenYes_HidesTheBoxOnlyAfterTheRecover()
    {
        Create();
        Copy("Show_autosave.cmix", 5);
        var newerCopy = await ReadAsync();
        provider!.GetRequiredService<UnsavedChanges>().MarkUnsaved();
        Page.Open();

        await Page.Opener.RecoverCopyCommand.ExecuteAsync(newerCopy.Copy);
        Assert.True(newerCopy.IsShown);
        Assert.True(Page.IsOpen);

        provider!.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        await Page.Opener.RecoverCopyCommand.ExecuteAsync(newerCopy.Copy);
        Assert.False(newerCopy.IsShown);
        Assert.False(Page.IsOpen);
        Assert.Null(ProjectFile.ProjectPath);
        Assert.True(ProjectFile.HasUnsavedChanges);
    }

    private void Create(params string[] recent)
    {
        var settingsPath = temp.File(StartPageSettings.FileName, JsonSerializer.Serialize(new { RecentProjects = recent.Select(path => new { Path = path }) }));
        provider = TestServiceProviderFactory.Create(services => services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath)));
    }

    private async Task<NewerCopy> ReadAsync()
    {
        var newerCopy = provider!.GetRequiredService<NewerCopy>();
        await newerCopy.ReadAsync();
        return newerCopy;
    }

    private FoundProject Copy(string name, int minutes)
    {
        var path = provider!.GetRequiredService<TempFolder>().PathOf(Path.Combine(AutoSaveFolder.TempFolderName, name));
        Write(path, minutes);
        return new FoundProject(path, QuitAt.AddMinutes(minutes));
    }

    private string Project(string name, int minutes)
    {
        var path = temp.PathOf(name);
        Write(path, minutes);
        return path;
    }

    private static void Write(string path, int minutes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ProjectSerializer.Save((ProjectModel)TestServiceProviderFactory.Create().GetRequiredService<Project>().ToModel(), path);
        File.SetLastWriteTime(path, QuitAt.AddMinutes(minutes));
    }
}
