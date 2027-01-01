// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO.Compression;
using System.Text;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Persistence;

// The ZIP of a project file: its two entries, a file from before the ZIP, a damaged file, and a save during a read.
public class ProjectArchiveTests : IDisposable
{
    private const string Json = "{ \"Name\": \"Été 夏天 yağmur\" }";
    private static byte[] Picture => [0x89, 0x50, 0x4E, 0x47, 0x00, 0xFF];

    private readonly TempFolder _folder = TempFolder.Create("projectarchive");
    private string _path => _folder.PathOf("show.cmix");
    private string _tempPath => _path + ".tmp";

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void WriteWithPicture_ThenRead_GivesTheSameProjectAndPicture()
    {
        ProjectArchive.WriteWithPicture(_path, Json, Picture);

        Assert.Equal(Json, ProjectArchive.ReadProject(_path));
        Assert.Equal(Picture, ProjectArchive.ReadPicture(_path));
    }

    [Fact]
    public void WriteWithPicture_OfAPicture_StoresItWithNoCompression()
    {
        ProjectArchive.WriteWithPicture(_path, Json, new byte[1000]);

        using var archive = ZipFile.OpenRead(_path);
        Assert.True(archive.GetEntry("preview.png").CompressedLength >= 1000);
    }

    [Fact]
    public void Write_WithNoPicture_MakesAZipWithTheProjectAlone()
    {
        ProjectArchive.Write(_path, Json);

        using (var archive = ZipFile.OpenRead(_path))
            Assert.Equal("project.json", Assert.Single(archive.Entries).FullName);
        Assert.Equal(Json, ProjectArchive.ReadProject(_path));
        Assert.Null(ProjectArchive.ReadPicture(_path));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadProject_OfAnOldFile_GivesItsTextWithoutTheMark(bool hasMark)
    {
        File.WriteAllText(_path, Json, new UTF8Encoding(hasMark));

        Assert.Equal(Json, ProjectArchive.ReadProject(_path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("P")]
    public void ReadProject_OfAFileWithLessThanTwoBytes_GivesItsText(string text)
    {
        File.WriteAllText(_path, text);

        Assert.Equal(text, ProjectArchive.ReadProject(_path));
    }

    [Fact]
    public void ReadPicture_OfAnOldFile_GivesNull()
    {
        File.WriteAllText(_path, Json);

        Assert.Null(ProjectArchive.ReadPicture(_path));
    }

    [Fact]
    public void Read_OfAZipCutInTheMiddle_ThrowsInvalidDataException()
    {
        ProjectArchive.WriteWithPicture(_path, Json, Picture);
        var bytes = File.ReadAllBytes(_path);
        File.WriteAllBytes(_path, bytes[..(bytes.Length / 2)]);

        Assert.Throws<InvalidDataException>(() => ProjectArchive.ReadProject(_path));
        Assert.Throws<InvalidDataException>(() => ProjectArchive.ReadPicture(_path));
    }

    [Fact]
    public void ReadProject_OfAZipWithNoProject_ThrowsAnErrorThatNamesTheEntry()
    {
        using (var archive = ZipFile.Open(_path, ZipArchiveMode.Create))
            archive.CreateEntry("other.txt");

        var error = Assert.Throws<InvalidDataException>(() => ProjectArchive.ReadProject(_path));

        Assert.Contains("project.json", error.Message);
    }

    [Fact]
    public void Write_TwoTimesWhileAReaderHoldsTheFile_KeepsTheOldBytesForTheReader()
    {
        ProjectArchive.Write(_path, "old");
        var oldBytes = File.ReadAllBytes(_path);
        using var reader = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        ProjectArchive.Write(_path, "second");
        ProjectArchive.Write(_path, "third");

        var readBytes = new byte[reader.Length];
        reader.ReadExactly(readBytes);
        Assert.Equal(oldBytes, readBytes);
        Assert.Equal("third", ProjectArchive.ReadProject(_path));
        Assert.False(File.Exists(_tempPath));
    }

    [Fact]
    public void Write_WhenTheTempFileIsLocked_LeavesTheFileAsItWas()
    {
        ProjectArchive.Write(_path, "old");

        using (new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            Assert.Throws<IOException>(() => ProjectArchive.Write(_path, "new"));

        Assert.Equal("old", ProjectArchive.ReadProject(_path));
    }

    // Half of a surrogate pair has no UTF-8 form, so the write stops after it made the temp file.
    [Fact]
    public void Write_ThatStopsInTheMiddle_LeavesTheFileAsItWasAndTheNextWriteSucceeds()
    {
        ProjectArchive.Write(_path, "old");

        Assert.Throws<EncoderFallbackException>(() => ProjectArchive.Write(_path, "new \uD800"));
        Assert.True(File.Exists(_tempPath));
        Assert.Equal("old", ProjectArchive.ReadProject(_path));

        ProjectArchive.Write(_path, "new");
        Assert.Equal("new", ProjectArchive.ReadProject(_path));
        Assert.False(File.Exists(_tempPath));
    }

    [Fact]
    public void Write_OverAnOldTempFile_LeavesNoTempFile()
    {
        File.WriteAllText(_tempPath, new string('x', 10000));

        ProjectArchive.Write(_path, Json);

        Assert.Equal(Json, ProjectArchive.ReadProject(_path));
        Assert.False(File.Exists(_tempPath));
    }
}
