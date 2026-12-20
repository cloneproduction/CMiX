// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// Finds the repository root and lists its C# sources.
internal static class SourceTree
{
    public static string Root { get; } = FindRoot();

    public static IEnumerable<string> Files(string project)
    {
        var path = Path.Combine(Root, project);
        if (!Directory.Exists(path))
            return [];
        return Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file));
    }

    public static string Relative(string file) => Path.GetRelativePath(Root, file).Replace('\\', '/');

    private static bool IsBuildOutput(string file)
    {
        var relative = Relative(file);
        return relative.Contains("/obj/") || relative.Contains("/bin/");
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "CMiX.Hap.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("CMiX.Hap.slnx not found above the test assembly.");
    }
}
