// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using CMiX.Engine.Texturing;
using VL.Core.CompilerServices;

[assembly: AssemblyInitializer(typeof(ShaderFolderRegistration))]

namespace CMiX.Engine.Texturing;

/// <summary>
/// Registers the folder that holds the folder shaders of CMiX.Hap.Nodes, so the HapPlayer node finds HapToRgba.sdsl
/// from any patch. VL.Stride adds the shaders folder of each registered path to its effect system, as it does for the
/// folder of a patch. The folder of the source project comes first: vvvv compiles the project in memory, so the
/// assembly has no file. The folder of the assembly is the second choice, for a build on disk.
/// </summary>
public sealed class ShaderFolderRegistration : AssemblyInitializer<ShaderFolderRegistration>
{
    private const string ShaderFolder = "shaders";
    private const string ShaderFile = "HapToRgba.sdsl";
    private const int ParentLevels = 3;

    public override void CollectDependencies(DependencyCollector collector)
    {
        base.CollectDependencies(collector);
        var folder = FolderWithShader(Path.GetDirectoryName(SourceFile()));
        folder ??= FolderWithShader(Path.GetDirectoryName(typeof(ShaderFolderRegistration).Assembly.Location));
        if (folder != null)
            collector.AddPath(folder);
    }

    // The folder or the first of its parents that holds shaders/HapToRgba.sdsl. Null when none holds it.
    private static string? FolderWithShader(string? start)
    {
        if (string.IsNullOrEmpty(start))
            return null;
        var folder = new DirectoryInfo(start);
        for (var level = 0; level <= ParentLevels && folder != null; level++)
        {
            if (File.Exists(Path.Combine(folder.FullName, ShaderFolder, ShaderFile)))
                return folder.FullName;
            folder = folder.Parent;
        }
        return null;
    }

    // The compiler writes the path of this source file.
    private static string SourceFile([CallerFilePath] string path = "") => path;
}
