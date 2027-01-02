// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Security.AccessControl;
using System.Security.Principal;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

public class ProjectCopiesTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("project-copies");
    private readonly AutoSaveState state = new();
    private readonly IServiceProvider provider = TestServiceProviderFactory.Create();
    private readonly ProjectCopies copies;

    public ProjectCopiesTests() => copies = Create(temp.Path);

    private ProjectCopies Create(string tempFolder) =>
        new(provider.GetRequiredService<ProjectSession>(), state, tempFolder);

    public void Dispose() => temp.Dispose();

    private string DefaultFolder => temp.PathOf(ProjectCopies.TempFolderName);

    [AvaloniaFact]
    public void Folder_AChosenFolderThatExists_IsTheChosenFolder()
    {
        state.Folder = temp.Folder("Chosen");

        Assert.Equal(temp.PathOf("Chosen"), copies.Folder);
    }

    [AvaloniaFact]
    public void Folder_AChosenFolderThatDoesNotExist_IsTheDefaultFolder()
    {
        state.Folder = temp.PathOf("Missing");

        Assert.Equal(DefaultFolder, copies.Folder);
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("  ")]
    public void Folder_NoChosenFolder_IsTheDefaultFolderAndMakesNoFolder(string chosen)
    {
        state.Folder = chosen;

        Assert.Equal(DefaultFolder, copies.Folder);
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public void CreateFolder_CalledTwice_MakesTheFolderAndKeepsItsFiles()
    {
        Assert.Equal(DefaultFolder, copies.CreateFolder());
        var file = Path.Combine(DefaultFolder, "Show_autosave.cmix");
        File.WriteAllText(file, "x");

        Assert.Equal(DefaultFolder, copies.CreateFolder());
        Assert.True(File.Exists(file));
    }

    [AvaloniaFact]
    public void WriteLastSession_WithNoFolderOfCopies_MakesTheFolder()
    {
        copies.WriteLastSession();

        Assert.True(File.Exists(Path.Combine(DefaultFolder, "quit.cmix")));
    }

    [AvaloniaFact]
    public void WriteLastSession_AFolderThatCannotBeMadeTwoTimes_DoesNotThrowAndAddsNothingToTheLog()
    {
        // A file is in the place of the temp folder.
        var broken = Create(temp.File("file"));
        var log = provider.GetRequiredService<Log>();
        var entries = log.All.Count;

        broken.WriteLastSession();
        broken.WriteLastSession();

        Assert.Equal(entries, log.All.Count);
    }

    [AvaloniaFact]
    public async Task Copies_OfAProjectWithAPicture_HoldNoPicture()
    {
        var session = provider.GetRequiredService<ProjectSession>();
        var projectFile = provider.GetRequiredService<ProjectFile>();
        var log = provider.GetRequiredService<Log>();
        var time = new FakeTimeProvider();
        var autoSave = new AutoSave(session, projectFile, state, log, time, copies, 1);
        using var crashSave = new CrashSave(provider.GetRequiredService<Project>(), provider.GetRequiredService<SettingsSave>(),
                                            projectFile, copies, log, time, 1);
        provider.GetRequiredService<FakeOutputPicture>().Picture = [1, 2, 3];
        projectFile.ProjectPath = temp.PathOf("Show.cmix");
        await projectFile.SaveProjectCommand.ExecuteAsync(null);
        Assert.NotNull(ProjectArchive.ReadPicture(projectFile.ProjectPath));
        provider.GetRequiredService<Project>().Name.Value = "Changed";

        await autoSave.TickAsync();
        crashSave.Handle(new InvalidOperationException());
        copies.WriteLastSession();

        foreach (var name in new[] { "Show_autosave.cmix", "Show_crash.cmix", "quit.cmix" })
            Assert.Null(ProjectArchive.ReadPicture(Path.Combine(DefaultFolder, name)));
    }

    private static readonly DateTime QuitAt = new(2026, 11, 2, 21, 30, 0, DateTimeKind.Local);

    private FoundProject Copy(string name, int minutesAfterQuit)
    {
        var path = temp.File(Path.Combine(ProjectCopies.TempFolderName, name));
        var savedAt = QuitAt.AddMinutes(minutesAfterQuit);
        File.SetLastWriteTime(path, savedAt);
        return new FoundProject(path, savedAt);
    }

    [AvaloniaTheory]
    [InlineData("Show_autosave.cmix")]
    [InlineData("Show_crash.cmix")]
    [InlineData("1234_autosave.cmix")]
    public void FindNewestCopy_ACopyNewerThanTheLastSession_GivesItWithItsTime(string name)
    {
        Copy("quit.cmix", 0);
        Copy("Older_autosave.cmix", 1);
        var newest = Copy(name, 2);

        Assert.Equal(newest, copies.FindNewestCopy());
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FindNewestCopy_NoCopyNewerThanTheLastSession_GivesNull(int minutes)
    {
        Copy("quit.cmix", 0);
        Copy("Show_autosave.cmix", minutes);
        Copy("Show_crash.cmix", minutes);

        Assert.Null(copies.FindNewestCopy());
    }

    [AvaloniaTheory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void IsNewerThan_AProject_ComparesTheTimes(int minutes, bool isNewer)
    {
        var project = Copy("Show.cmix", 0);

        Assert.Equal(isNewer, ProjectCopies.IsNewerThan(Copy("Show_autosave.cmix", minutes), project.Path));
    }

    [AvaloniaTheory]
    [InlineData(@"X:\gone.cmix")]
    [InlineData("a\0path")]
    public void IsNewerThan_AProjectThatIsGone_IsTrue(string path)
    {
        Assert.True(ProjectCopies.IsNewerThan(Copy("Show_autosave.cmix", 0), path));
    }

    [AvaloniaFact]
    public void FindNewestCopy_NoLastSession_GivesTheNewestCopy()
    {
        Copy("Show_autosave.cmix", -20);
        var newest = Copy("Show_crash.cmix", -10);

        Assert.Equal(newest, copies.FindNewestCopy());
    }

    [AvaloniaFact]
    public void FindNewestCopy_AProjectAndAHalfWrittenCopy_GivesNull()
    {
        Copy("Show.cmix", 1);
        Copy("Show_autosave.cmix.tmp", 2);

        Assert.Null(copies.FindNewestCopy());
    }

    [AvaloniaFact]
    public void FindNewestCopy_AFolderThatDoesNotExist_GivesNullAndMakesNoFolder()
    {
        Assert.Null(copies.FindNewestCopy());
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public void FindNewestCopy_AFolderThatCannotBeRead_GivesNull()
    {
        Copy("Show_autosave.cmix", 1);
        var closed = new DirectoryInfo(DefaultFolder);
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        var security = closed.GetAccessControl();
        security.AddAccessRule(rule);
        closed.SetAccessControl(security);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => closed.GetFiles());

            Assert.Null(copies.FindNewestCopy());
        }
        finally
        {
            security.RemoveAccessRule(rule);
            closed.SetAccessControl(security);
        }
    }
}
