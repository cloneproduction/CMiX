// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

public class ProjectCopiesTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("project-copies");
    private readonly AutoSaveState state = new();
    private readonly ProjectCopies copies;

    public ProjectCopiesTests() => copies = new ProjectCopies(state, temp.Path);

    public void Dispose() => temp.Dispose();

    private string DefaultFolder => temp.PathOf(AutoSaveFolder.TempFolderName);

    [Fact]
    public void Folder_AChosenFolderThatExists_IsTheChosenFolder()
    {
        state.Folder = temp.Folder("Chosen");

        Assert.Equal(temp.PathOf("Chosen"), copies.Folder);
    }

    [Fact]
    public void Folder_NoChosenFolder_IsTheDefaultFolderAndMakesNoFolder()
    {
        Assert.Equal(DefaultFolder, copies.Folder);
        Assert.False(Directory.Exists(DefaultFolder));
    }

    [Fact]
    public void CreateFolder_CalledTwice_MakesTheFolderAndKeepsItsFiles()
    {
        Assert.Equal(DefaultFolder, copies.CreateFolder());
        var file = Path.Combine(DefaultFolder, "Show_autosave.cmix");
        File.WriteAllText(file, "x");

        Assert.Equal(DefaultFolder, copies.CreateFolder());
        Assert.True(File.Exists(file));
    }
}
