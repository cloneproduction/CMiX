// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// An exception that ends the process leaves a line in the crash log and a copy of the project.
public class CrashSaveTests : IDisposable
{
    private const int ProcessId = 4321;

    private readonly TempFolder temp = TempFolder.Create("crash-save");
    private readonly AutoSaveState state = new();
    private readonly Project project;
    private readonly ProjectFile projectFile;
    private readonly StudioSettingsFile settingsFile;

    public CrashSaveTests()
    {
        var provider = TestServiceProviderFactory.Create();
        project = provider.GetRequiredService<Project>();
        projectFile = provider.GetRequiredService<ProjectFile>();
        settingsFile = provider.GetRequiredService<StudioSettingsFile>();
    }

    public void Dispose()
    {
        TestServiceProviderFactory.RemoveSettingsFolderOf(settingsFile);
        temp.Dispose();
    }

    private string DefaultFolder => temp.PathOf(AutoSaveFolder.TempFolderName);

    private string ProcessCopy => Path.Combine(DefaultFolder, "4321_crash.cmix");

    private CrashSave Create() => Create(temp.Path);

    private CrashSave Create(string tempFolder) => new(project, settingsFile, projectFile, state, tempFolder, ProcessId);

    [AvaloniaFact]
    public void Handle_AnException_WritesTheExceptionToTheLogNextToTheCopy()
    {
        Create().Handle(new InvalidOperationException("the crash of the test"));

        Assert.Contains("the crash of the test", File.ReadAllText(Path.Combine(DefaultFolder, "cmix-crash.txt")));
        Assert.True(File.Exists(ProcessCopy));
    }

    [AvaloniaFact]
    public void Handle_AProjectWithNoPath_WritesTheCopyOfTheProcessInANewFolder()
    {
        project.CompositionManager.AddItem(typeof(Composition));
        Assert.False(Directory.Exists(DefaultFolder));

        Create().Handle(new InvalidOperationException());

        var saved = ProjectSerializer.Load(ProcessCopy);
        Assert.Single(saved.CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Handle_AProjectWithAPath_WritesTheCopyWithItsName()
    {
        project.CompositionManager.AddItem(typeof(Composition));
        projectFile.ProjectPath = temp.PathOf("Show.cmix");

        Create().Handle(new InvalidOperationException());

        var saved = ProjectSerializer.Load(Path.Combine(DefaultFolder, "Show_crash.cmix"));
        Assert.Single(saved.CompositionManager.ManagerData.Items);
        Assert.False(File.Exists(ProcessCopy));
        Assert.False(File.Exists(projectFile.ProjectPath));
    }

    [AvaloniaFact]
    public void Handle_AChosenFolderThatExists_GetsTheCopyAndTheLog()
    {
        state.Folder = temp.Folder("Chosen");

        Create().Handle(new InvalidOperationException());

        Assert.True(File.Exists(AutoSaveFolder.CrashCopyOf(state.Folder, null, ProcessId)));
        Assert.True(File.Exists(Path.Combine(state.Folder, CrashSave.LogFileName)));
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [AvaloniaFact]
    public void Handle_WhenAutoSaveIsOff_WritesTheCopy()
    {
        state.IsEnabled = false;

        Create().Handle(new InvalidOperationException());

        Assert.True(File.Exists(ProcessCopy));
    }

    [AvaloniaFact]
    public void Handle_CalledTwice_KeepsBothLinesAndTheLastProject()
    {
        var crashSave = Create();
        crashSave.Handle(new InvalidOperationException("the first crash"));
        project.CompositionManager.AddItem(typeof(Composition));

        crashSave.Handle(new InvalidOperationException("the second crash"));

        var text = File.ReadAllText(Path.Combine(DefaultFolder, CrashSave.LogFileName));
        Assert.Contains("the first crash", text);
        Assert.Contains("the second crash", text);
        Assert.Single(ProjectSerializer.Load(ProcessCopy).CompositionManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Handle_AFolderThatCannotBeMade_DoesNotThrowAndWritesTheCopyLater()
    {
        // A file is in the place of the temp folder, so the folder of the copies cannot be made.
        var crashSave = Create(temp.File("blocked"));

        crashSave.Handle(new InvalidOperationException());
        crashSave.Handle(new InvalidOperationException());
        Assert.False(Directory.Exists(temp.PathOf("blocked")));

        state.Folder = temp.Folder("Good");
        crashSave.Handle(new InvalidOperationException());
        Assert.True(File.Exists(AutoSaveFolder.CrashCopyOf(state.Folder, null, ProcessId)));
    }

    [AvaloniaFact]
    public void CrashSave_FromTheContainer_IsBuiltWithTheLoadedState()
    {
        var chosen = temp.Folder("Chosen");
        var provider = TestServiceProviderFactory.Create();
        var file = provider.GetRequiredService<StudioSettingsFile>();
        file.Save(new StudioSettings { AutoSave = new AutoSaveSettings { Folder = chosen } });

        Assert.NotNull(provider.GetRequiredService<CrashSave>());
        Assert.Equal(chosen, provider.GetRequiredService<AutoSaveState>().Folder);

        TestServiceProviderFactory.RemoveSettingsFolderOf(file);
    }
}
