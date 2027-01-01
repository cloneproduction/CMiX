// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Persistence;

public class ProjectSerializerTests : IDisposable
{
    private const string Json = "{ \"Name\": \"\u00C9t\u00E9 \u590F\u5929 ya\u011Fmur\" }";

    private readonly TempFolder _folder = TempFolder.Create("projectserializer");
    private string _path => _folder.PathOf("settings.json");
    private string _tempPath => _path + ".tmp";

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void WriteFile_OfATextThatIsNotAscii_WritesUtf8WithNoMark()
    {
        ProjectSerializer.WriteFile(_path, Json);

        Assert.Equal(new UTF8Encoding(false).GetBytes(Json), File.ReadAllBytes(_path));
        Assert.False(File.Exists(_tempPath));
    }

    [Fact]
    public void WriteFile_OfAShorterText_ReplacesTheWholeFile()
    {
        File.WriteAllText(_path, new string('a', 10000));
        File.WriteAllText(_tempPath, new string('b', 10000));

        ProjectSerializer.WriteFile(_path, Json);

        Assert.Equal(Json, File.ReadAllText(_path));
        Assert.False(File.Exists(_tempPath));
    }

    [Fact]
    public void WriteFile_WhileTheTempFileIsLocked_KeepsTheOldFileAndTheNextWriteWorks()
    {
        ProjectSerializer.WriteFile(_path, "{}");

        using (File.Open(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            Assert.Throws<IOException>(() => ProjectSerializer.WriteFile(_path, Json));
        Assert.Equal("{}", File.ReadAllText(_path));

        ProjectSerializer.WriteFile(_path, Json);

        Assert.Equal(Json, File.ReadAllText(_path));
        Assert.False(File.Exists(_tempPath));
    }
}
