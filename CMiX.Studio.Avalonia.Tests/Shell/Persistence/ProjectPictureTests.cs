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
        project.CompositionManager.Edits.AddItem(typeof(Composition));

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
        project.CompositionManager.Edits.AddItem(typeof(Composition));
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

    // The first save holds one new composition, and the second save holds two.
    private async Task StartASaveDuringASave(Func<Task> first, Func<Task> second, Func<Task> beforeTheEnd)
    {
        var held = new TaskCompletionSource<byte[]?>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        output.HeldPicture = held;
        var firstSave = first();
        output.HeldPicture = null;
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var secondSave = second();

        // A second save that does not wait ends here.
        await Task.WhenAny(secondSave, Task.Delay(300));
        await beforeTheEnd();
        held.SetResult(FilePicture);
        await firstSave;
        await secondSave;
    }

    private Task StartASaveDuringASave(Func<Task> first, Func<Task> second) =>
        StartASaveDuringASave(first, second, () => Task.CompletedTask);

    private static int CompositionsIn(string path) =>
        ProjectSerializer.Load(path).CompositionManager.ManagerData.Items.Count();

    [AvaloniaFact]
    public async Task SaveProject_WithAnEditDuringASave_WritesTheEditLast()
    {
        projectFile.ProjectPath = ShowPath;

        await StartASaveDuringASave(Save, Save);

        Assert.Equal(2, CompositionsIn(ShowPath));
        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task NewProject_WithTheAnswerSaveDuringASave_WritesTheEditLast()
    {
        provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.Save;
        projectFile.ProjectPath = ShowPath;

        await StartASaveDuringASave(Save, New);

        Assert.Equal(2, CompositionsIn(ShowPath));
        Assert.Empty(project.CompositionManager.ManagerData.Items);
        Assert.Null(projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task SaveAsProject_DuringAFailedSaveTwoTimes_WritesBothTimes()
    {
        var errors = new List<LogEntry>();
        provider.GetRequiredService<Log>().ErrorOfActionAdded += (_, added) => errors.Add(added);

        for (var round = 1; round <= 2; round++)
        {
            projectFile.ProjectPath = temp.PathOf(Path.Combine("missing", "show.cmix"));

            await StartASaveDuringASave(Save, SaveAs);

            Assert.Equal(round, errors.Count);
            Assert.Equal(2 * round, CompositionsIn(SaveAsPath));
            Assert.Equal(SaveAsPath, projectFile.ProjectPath);
            Assert.False(projectFile.HasUnsavedChanges);
        }
    }

    [AvaloniaFact]
    public async Task SaveAsProject_DuringASave_WritesBothFilesAndTakesTheNewPath()
    {
        projectFile.ProjectPath = ShowPath;

        await StartASaveDuringASave(Save, SaveAs);

        Assert.Equal(1, CompositionsIn(ShowPath));
        Assert.Equal(2, CompositionsIn(SaveAsPath));
        Assert.Equal(SaveAsPath, projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task SaveAsProject_ToThePathBeforeWhileThePathChanges_TakesItsPath()
    {
        projectFile.ProjectPath = SaveAsPath;

        await StartASaveDuringASave(Save, SaveAs, () =>
        {
            projectFile.ProjectPath = NextPath;
            return Task.CompletedTask;
        });

        Assert.Equal(2, CompositionsIn(SaveAsPath));
        Assert.Equal(SaveAsPath, projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task SaveProject_WithAnEditDuringASaveAs_KeepsTheNewPathAndTheUnsavedChange()
    {
        projectFile.ProjectPath = ShowPath;

        await StartASaveDuringASave(SaveAs, Save);

        Assert.Equal(1, CompositionsIn(SaveAsPath));
        Assert.Equal(2, CompositionsIn(ShowPath));
        Assert.Equal(SaveAsPath, projectFile.ProjectPath);
        Assert.True(projectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task NewProject_WhileASecondSaveWaits_GivesTheOldFileNoPicture()
    {
        projectFile.ProjectPath = ShowPath;

        await StartASaveDuringASave(Save, Save, async () =>
        {
            await New();
            output.Picture = NewPicture;
        });

        Assert.Equal(2, CompositionsIn(ShowPath));
        Assert.Null(ProjectArchive.ReadPicture(ShowPath));
        Assert.Null(projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
        output.Picture = null;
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
        project.CompositionManager.Edits.AddItem(typeof(Composition));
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
