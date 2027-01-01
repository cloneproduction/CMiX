// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The start page without its views: no control, no brush, and two classes that read the files.
public class StartPageLayerTests
{
    private static readonly string[] Readers = ["ProjectCardReader.cs", "ProjectsFolderSearch.cs"];

    private static readonly string Folder = Path.Combine("CMiX.Studio.Avalonia", "Shell", "Projects") + Path.DirectorySeparatorChar;
    private static readonly Regex ViewType = new(@"\bAvalonia\.(Controls|Media|Views)\b|\bViews\.");
    private static readonly Regex FileRead = new(@"\b(File|Directory|ProjectArchive)\.|\b(FileInfo|DirectoryInfo|FileStream|FileSystemEnumerable|StreamReader)\b");

    [Fact]
    public void SourceFiles_OfTheStartPage_NameNoView()
    {
        Assert.Empty(FilesWith(ViewType));
    }

    [Fact]
    public void SourceFiles_OfTheStartPage_ReadAFileOnlyInTheTwoReaders()
    {
        Assert.Equal(Readers, FilesWith(FileRead).Order(StringComparer.Ordinal));
    }

    private static List<string> FilesWith(Regex pattern) =>
        SourceTree.CSharpFiles()
            .Where(file => SourceTree.Relative(file).StartsWith(Folder, StringComparison.Ordinal))
            .Where(file => pattern.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetFileName(file))
            .ToList();
}
