// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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

    private string DefaultFolder => temp.PathOf(AutoSaveFolder.TempFolderName);

    [AvaloniaFact]
    public void Folder_AChosenFolderThatExists_IsTheChosenFolder()
    {
        state.Folder = temp.Folder("Chosen");

        Assert.Equal(temp.PathOf("Chosen"), copies.Folder);
    }

    [AvaloniaFact]
    public void Folder_NoChosenFolder_IsTheDefaultFolderAndMakesNoFolder()
    {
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
        using var crashSave = new CrashSave(provider.GetRequiredService<Project>(), provider.GetRequiredService<SettingsFile<StudioSettings>>(),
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
}
