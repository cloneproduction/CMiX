// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO.Compression;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class ProjectCardReaderTests : IDisposable
{
    private static readonly DateTime SavedAt = new(2026, 11, 2, 21, 30, 0, DateTimeKind.Local);

    private readonly TempFolder temp = TempFolder.Create("projectcardreader");
    private readonly ProjectCardReader reader = new();

    public void Dispose() => temp.Dispose();

    [Fact]
    public async Task ReadAsync_AFileWithAPicture_GivesItsDateAndItsPicture()
    {
        var path = temp.PathOf("show.cmix");
        ProjectArchive.WriteWithPicture(path, "{}", [1, 2, 3]);
        File.SetLastWriteTime(path, SavedAt);

        var file = await reader.ReadAsync(path);

        Assert.Equal(SavedAt, file!.SavedAt);
        Assert.Equal([1, 2, 3], file.Picture!);
    }

    [Fact]
    public async Task ReadAsync_AnOldJsonFile_GivesItsDateAndNoPicture()
    {
        var path = temp.File("old.cmix", "{}");
        File.SetLastWriteTime(path, SavedAt);

        Assert.Equal(new ProjectCardFile(SavedAt, null), await reader.ReadAsync(path));
    }

    [Fact]
    public async Task ReadAsync_ABrokenZip_GivesItsDateAndNoPicture()
    {
        var path = temp.File("broken.cmix", "PK and no more");
        File.SetLastWriteTime(path, SavedAt);

        Assert.Equal(new ProjectCardFile(SavedAt, null), await reader.ReadAsync(path));
    }

    [Fact]
    public async Task ReadAsync_AZipWithDamagedPictureData_GivesNoPicture()
    {
        var path = temp.PathOf("damaged.cmix");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        using (var content = archive.CreateEntry("preview.png").Open())
            content.Write(new byte[1000]);
        var bytes = File.ReadAllBytes(path);
        // The data of the first entry starts after its header of 30 bytes and its name.
        bytes.AsSpan(30 + "preview.png".Length, 8).Fill(0xFF);
        File.WriteAllBytes(path, bytes);

        var file = await reader.ReadAsync(path);

        Assert.NotNull(file);
        Assert.Null(file.Picture);
    }

    [Fact]
    public async Task ReadAsync_ALockedFile_GivesNoPicture()
    {
        var path = temp.PathOf("locked.cmix");
        ProjectArchive.WriteWithPicture(path, "{}", [1, 2, 3]);
        using var writer = File.Open(path, FileMode.Open, FileAccess.Write, FileShare.None);

        var file = await reader.ReadAsync(path);

        Assert.NotNull(file);
        Assert.Null(file.Picture);
    }

    [Theory]
    [InlineData("gone.cmix")]
    [InlineData("a\0b.cmix")]
    [InlineData("a<b>|?.cmix")]
    [InlineData("")]
    public async Task ReadAsync_AFileThatIsNotThere_GivesNull(string name)
    {
        Assert.Null(await reader.ReadAsync(temp.Path + Path.DirectorySeparatorChar + name));
        Assert.Null(await reader.ReadAsync(name));
    }
}
