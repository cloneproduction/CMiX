// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

public class AutoSaveFolderTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.Create("autosave-folder");

    public void Dispose() => temp.Dispose();

    [Fact]
    public void Resolve_AChosenFolderThatExists_GivesTheChosenFolder()
    {
        var chosen = temp.Folder("Recovery");

        Assert.Equal(chosen, AutoSaveFolder.Resolve(chosen, temp.Path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Resolve_NoChosenFolder_GivesTheFolderInTheTempFolder(string? chosen)
    {
        Assert.Equal(temp.PathOf("CMiX"), AutoSaveFolder.Resolve(chosen, temp.Path));
    }

    [Fact]
    public void Resolve_AChosenFolderThatDoesNotExist_GivesTheFolderInTheTempFolder()
    {
        Assert.Equal(temp.PathOf("CMiX"), AutoSaveFolder.Resolve(temp.PathOf("Missing"), temp.Path));
    }

    [Fact]
    public void Resolve_NoChosenFolder_CreatesNoFolder()
    {
        var folder = AutoSaveFolder.Resolve("", temp.Path);

        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void CopyOfProject_AProjectPath_GivesTheProjectNameWithTheSuffix()
    {
        Assert.Equal(temp.PathOf("Show_autosave.cmix"), AutoSaveFolder.CopyOfProject(temp.Path, @"C:\shows\Show.cmix"));
    }

    [Fact]
    public void CopyOfProcess_AProcessId_GivesTheIdWithTheSuffix()
    {
        Assert.Equal(temp.PathOf("1234_autosave.cmix"), AutoSaveFolder.CopyOfProcess(temp.Path, 1234));
    }

    [Fact]
    public void CopyOf_AProjectPath_GivesTheCopyOfTheProject()
    {
        Assert.Equal(temp.PathOf("Show_autosave.cmix"), AutoSaveFolder.CopyOf(temp.Path, @"C:\shows\Show.cmix", 1234));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CopyOf_NoProjectPath_GivesTheCopyOfTheProcess(string? projectPath)
    {
        Assert.Equal(temp.PathOf("1234_autosave.cmix"), AutoSaveFolder.CopyOf(temp.Path, projectPath, 1234));
    }

    [Fact]
    public void CrashCopyOf_AProjectPath_GivesTheProjectNameWithTheCrashSuffix()
    {
        Assert.Equal(temp.PathOf("Show_crash.cmix"), AutoSaveFolder.CrashCopyOf(temp.Path, @"C:\shows\Show.cmix", 1234));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CrashCopyOf_NoProjectPath_GivesTheIdWithTheCrashSuffix(string? projectPath)
    {
        Assert.Equal(temp.PathOf("1234_crash.cmix"), AutoSaveFolder.CrashCopyOf(temp.Path, projectPath, 1234));
    }

    [Theory]
    [InlineData(@"C:\temp\28624_autosave.cmix", true)]
    [InlineData(@"C:\temp\28624_crash.cmix", true)]
    [InlineData(@"C:\temp\2027b_autosave.cmix", false)]
    [InlineData(@"C:\28624\Show_crash.cmix", false)]
    public void IsCopyOfProcess_ACopy_IsTrueWhenItsNameHasDigitsOnly(string path, bool isCopyOfProcess)
    {
        Assert.Equal(isCopyOfProcess, AutoSaveFolder.IsCopyOfProcess(path));
    }

    [Theory]
    [InlineData(@"C:\temp\Show_autosave.cmix", "Show")]
    [InlineData(@"C:\temp\Show_Crash.cmix", "Show")]
    [InlineData(@"C:\temp\Show_crash_autosave.cmix", "Show_crash")]
    [InlineData(@"C:\temp\1234_autosave.cmix", "1234")]
    public void ProjectNameOf_ACopy_GivesItsNameWithoutTheSuffix(string path, string name)
    {
        Assert.Equal(name, AutoSaveFolder.ProjectNameOf(path));
    }

    [Fact]
    public void QuitFile_AFolder_GivesTheQuitFileInTheFolder()
    {
        Assert.Equal(temp.PathOf("quit.cmix"), AutoSaveFolder.QuitFile(temp.Path));
    }

    [Theory]
    [InlineData(@"C:\shows\Show_autosave.cmix")]
    [InlineData(@"C:\shows\1234_Crash.CMIX")]
    [InlineData(@"C:\shows\Quit.cmix")]
    [InlineData("quit.cmix")]
    public void IsCopy_TheNameOfACopy_GivesTrue(string path)
    {
        Assert.True(AutoSaveFolder.IsCopy(path));
    }

    [Theory]
    [InlineData(@"C:\shows\Show.cmix")]
    [InlineData(@"C:\shows_autosave\Show.cmix")]
    [InlineData(@"C:\shows\Show_autosave 2.cmix")]
    [InlineData(@"C:\shows\Do not quit.cmix")]
    public void IsCopy_TheNameOfAProject_GivesFalse(string path)
    {
        Assert.False(AutoSaveFolder.IsCopy(path));
    }

    [Theory]
    [InlineData(@"C:\shows\Quit.cmix", true)]
    [InlineData("quit.cmix", true)]
    [InlineData(@"C:\shows\quit_autosave.cmix", false)]
    [InlineData(@"C:\quit.cmix\Show.cmix", false)]
    public void IsQuitFile_ANameOfAFile_IsTrueOnlyForTheLastSession(string path, bool isQuitFile)
    {
        Assert.Equal(isQuitFile, AutoSaveFolder.IsQuitFile(path));
    }
}
