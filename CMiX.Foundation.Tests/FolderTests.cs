// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Foundation.Tests;

// A file of CMiX.Foundation.Tests has the namespace of its folder.
public class FolderTests
{
    private const string Project = "CMiX.Foundation.Tests";

    private static List<string> Files()
    {
        var root = Path.Combine(RepositoryRoot.Find(), Project);
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("bin/", StringComparison.Ordinal) && !file.StartsWith("obj/", StringComparison.Ordinal))
            .Select(file => $"{Project}/{file}")
            .ToList();
    }

    private static string NamespaceOf(string file) =>
        FileNamespace.Of(Path.Combine(RepositoryRoot.Find(), file));

    [Fact]
    public void Namespace_OfEachTestFile_IsItsFolder()
    {
        var files = Files();

        var wrong = files.Where(file => NamespaceOf(file) != FileNamespace.OfFolder(file))
            .Select(file => $"{file}: {NamespaceOf(file)}, expected {FileNamespace.OfFolder(file)}")
            .ToList();

        Assert.True(files.Count > 10, $"Only {files.Count} files were found. The scan is broken.");
        Assert.True(wrong.Count == 0,
            $"{wrong.Count} files have a namespace that is not their folder:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }
}
