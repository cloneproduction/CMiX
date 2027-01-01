// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// The picture of a project: in the files that Save and Save As write, after an open, and when another project opens.
public class ProjectPictureTests : IDisposable
{
    private static byte[] FilePicture => [1, 2, 3];
    private static byte[] NewPicture => [4, 5, 6, 7];

    private readonly TempFolder temp = TempFolder.Create("project-picture");
    private readonly IServiceProvider provider;
    private readonly FakeOutputPicture output;
    private readonly ProjectPicture picture;
    private readonly Project project;
    private readonly ProjectFile projectFile;

    public ProjectPictureTests()
    {
        provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton<IDialogService>(_ => new DialogService(new FakeFileDialogManager(SaveAsPath))));
        output = provider.GetRequiredService<FakeOutputPicture>();
        picture = provider.GetRequiredService<ProjectPicture>();
        project = provider.GetRequiredService<Project>();
        projectFile = provider.GetRequiredService<ProjectFile>();
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
    }

    public void Dispose() => temp.Dispose();

    private string ShowPath => temp.PathOf("show.cmix");

    // The answer of the save file dialog.
    private string SaveAsPath => temp.PathOf("save-as.cmix");

    private string NextPath => temp.PathOf("next.cmix");

    private string WriteShowWithPicture()
    {
        ProjectSerializer.SaveWithPicture((ProjectModel)project.ToModel(), ShowPath, FilePicture);
        return ShowPath;
    }

    // The picture stands in the file with no compression, so the last header of an entry is its header.
    private string WriteShowWithABrokenPicture()
    {
        var bytes = File.ReadAllBytes(WriteShowWithPicture());
        bytes[bytes.AsSpan().LastIndexOf("PK\u0003\u0004"u8)] = 0;
        File.WriteAllBytes(ShowPath, bytes);
        return ShowPath;
    }

    private Task Save() => projectFile.SaveProjectCommand.ExecuteAsync(null);

    private Task SaveAs() => projectFile.SaveAsProjectCommand.ExecuteAsync(null);

    private Task New() => projectFile.NewProjectCommand.ExecuteAsync(null);

    private async Task AssertTheNextSaveWritesNoPicture()
    {
        projectFile.ProjectPath = NextPath;
        await Save();
        Assert.Null(ProjectArchive.ReadPicture(NextPath));
    }

    [AvaloniaFact]
    public async Task SaveProject_WithAnEngine_WritesTheNewPicture()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());
        output.Picture = NewPicture;

        await Save();

        Assert.Equal(NewPicture, ProjectArchive.ReadPicture(ShowPath));
    }

    [AvaloniaFact]
    public async Task SaveProject_WithNoEngineAfterAnOpen_KeepsThePictureOfTheFile()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());
        project.CompositionManager.AddItem(typeof(Composition));

        await Save();

        Assert.Single(ProjectSerializer.Load(ShowPath).CompositionManager.ManagerData.Items);
        Assert.Equal(FilePicture, ProjectArchive.ReadPicture(ShowPath));
    }

    [AvaloniaFact]
    public async Task SaveAsProject_WithNoEngine_WritesThePictureOfTheFirstFile()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());

        await SaveAs();

        Assert.Equal(SaveAsPath, projectFile.ProjectPath);
        Assert.Equal(FilePicture, ProjectArchive.ReadPicture(SaveAsPath));
    }

    [AvaloniaFact]
    public async Task NewProject_ThenASaveWithNoEngine_WritesNoPicture()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());

        await New();

        await AssertTheNextSaveWritesNoPicture();
    }

    [AvaloniaFact]
    public async Task RecoverProjectFromPath_ThenASaveWithNoEngine_WritesNoPicture()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());

        await projectFile.RecoverProjectFromPath(ShowPath);

        await AssertTheNextSaveWritesNoPicture();
    }

    // Load from Engine ends with ClearPath.
    [AvaloniaFact]
    public async Task ClearPath_ThenASaveWithNoEngine_WritesNoPicture()
    {
        await projectFile.OpenProjectFromPath(WriteShowWithPicture());

        projectFile.ClearPath();

        await AssertTheNextSaveWritesNoPicture();
    }

    [AvaloniaFact]
    public async Task NewProject_DuringASave_LeavesTheNewProjectAlone()
    {
        projectFile.ProjectPath = ShowPath;

        await AssertNewDuringTheSaveLeavesTheNewProjectAlone(Save, ShowPath);
    }

    [AvaloniaFact]
    public async Task NewProject_DuringASaveAs_LeavesTheNewProjectAlone()
    {
        await AssertNewDuringTheSaveLeavesTheNewProjectAlone(SaveAs, SaveAsPath);
    }

    private async Task AssertNewDuringTheSaveLeavesTheNewProjectAlone(Func<Task> save, string path)
    {
        project.CompositionManager.AddItem(typeof(Composition));
        output.HeldPicture = new TaskCompletionSource<byte[]?>();
        var saved = save();
        await New();
        Assert.False(saved.IsCompleted);

        output.HeldPicture.SetResult(NewPicture);
        await saved;

        Assert.Single(ProjectSerializer.Load(path).CompositionManager.ManagerData.Items);
        Assert.Equal(NewPicture, ProjectArchive.ReadPicture(path));
        Assert.Equal($"Saved {Path.GetFileName(path)}", provider.GetRequiredService<Log>().Latest?.Text);
        Assert.Null(projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
        output.HeldPicture = null;
        await AssertTheNextSaveWritesNoPicture();
    }

    [AvaloniaFact]
    public async Task OpenProjectFromPath_AFileWithABrokenPicture_OpensTheProjectWithNoPicture()
    {
        var path = WriteShowWithABrokenPicture();
        Assert.ThrowsAny<Exception>(() => ProjectArchive.ReadPicture(path));

        await projectFile.OpenProjectFromPath(path);

        Assert.Equal(path, projectFile.ProjectPath);
        Assert.Equal("Opened show.cmix", provider.GetRequiredService<Log>().Latest?.Text);
        await AssertTheNextSaveWritesNoPicture();
    }

    [AvaloniaFact]
    public async Task SaveProject_AfterTwoFailedSaves_WritesThePicture()
    {
        var errors = new List<LogEntry>();
        provider.GetRequiredService<Log>().ErrorOfActionAdded += (_, added) => errors.Add(added);
        var path = temp.PathOf(Path.Combine("missing", "show.cmix"));
        projectFile.ProjectPath = path;
        output.Picture = NewPicture;

        await Save();
        Assert.Single(errors);
        await Save();
        Assert.Equal(2, errors.Count);

        temp.Folder("missing");
        output.Picture = null;
        await Save();

        Assert.Equal(2, errors.Count);
        Assert.Equal(NewPicture, ProjectArchive.ReadPicture(path));
    }

    [AvaloniaFact]
    public async Task SaveProject_WithAPicture_LeavesNoUnsavedChange()
    {
        projectFile.ProjectPath = ShowPath;
        project.CompositionManager.AddItem(typeof(Composition));
        output.Picture = NewPicture;
        Assert.True(projectFile.HasUnsavedChanges);

        await Save();

        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task TakeAsync_DuringTheReadOfAFile_GivesThePictureOfTheFile()
    {
        var read = picture.ReadFromAsync(WriteShowWithPicture());

        var taken = await picture.TakeAsync();

        Assert.Equal(FilePicture, taken);
        await read;
    }

    [AvaloniaFact]
    public async Task Clear_DuringTheReadOfAFile_LeavesNoPicture()
    {
        var read = picture.ReadFromAsync(WriteShowWithPicture());

        picture.Clear();
        await read;

        Assert.Null(await picture.TakeAsync());
    }
}
