// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests;

public class FolderTests
{
    private const string Project = "CMiX.Core";

    // CMiX.Foundation is the base of CMiX.Core, and its files follow the same rule.
    private const string Foundation = "CMiX.Foundation";

    private const string Studio = "CMiX.Studio.Avalonia";

    private const string ConsoleHost = "CMiX.Console";

    private const string Registration = "CMiX.Core/DependencyInjection/CMiXServiceCollectionExtensions.cs";

    // A file of CMiX.Core, or a folder that ends with a slash, and the namespace that its files keep.
    private static readonly (string Path, string Namespace, string Reason)[] Exceptions =
    [
        ("Assets/Mesh/Mesh.cs", "CMiX.Core", "the engine patch loses Mesh when its namespace changes"),
        ("Assets/Mesh/MeshModel.cs", "CMiX.Core", "a model has the namespace of its class"),
        ("Assets/Mesh/MeshType.cs", "CMiX.Core", "the enum stays beside Mesh"),
        ("Modulation/Modifiers/Camera/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Color/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Compositing/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Layer/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Spread/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Text/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Transform/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Modifiers/Visibility/", "CMiX.Core.Modulation.Modifiers", "one namespace holds all the modifiers"),
        ("Modulation/Values/", "CMiX.Core.Modulation", "the patch and the saved files name the modulatable values"),
        ("Modulation/Modulators/Timed/", "CMiX.Core.Modulation.Modulators", "one namespace holds all the modulators"),
        ("Modulation/Modulators/Signal/", "CMiX.Core.Modulation.Modulators", "one namespace holds all the modulators"),
        ("Modulation/Modulators/Redis/", "CMiX.Core.Modulation.Modulators", "one namespace holds all the modulators"),
        ("Modulation/Modulators/Tracking/", "CMiX.Core.Modulation.Modulators", "one namespace holds all the modulators"),
        ("Shaders/", "CMiX.Shaders", "the VL patches and the shader files name it"),
    ];

    private const string Networking = "CMiX.Foundation/Networking";

    // A folder of Networking, and the other folders of Networking that its files name.
    private static readonly (string Folder, string[] Names)[] NetworkingFolders =
    [
        ("Connection", []),
        ("Messages", []),
        ("LiveValues", ["Connection"]),
        ("Sync", ["Connection", "Messages"]),
    ];

    // A file that names a folder outside its row.
    private static readonly (string File, string Folder)[] NetworkingExceptions =
    [
        // The envelope carries the version of the protocol.
        ($"{Networking}/Messages/MessageEnvelope.cs", "Sync"),
    ];

    private static readonly string[] RedisFolders =
    [
        $"{Networking}/Connection/",
        $"{Networking}/LiveValues/",
        $"{Networking}/Sync/Store/",
    ];

    // The C# files of CMiX.Core and of CMiX.Foundation, as paths from the folder of the repository.
    private static List<string> Files() => FilesOf(Project).Concat(FilesOf(Foundation)).ToList();

    private static IEnumerable<string> FilesOf(string project)
    {
        var root = Path.Combine(RepositoryRoot.Find(), project);
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("bin/", StringComparison.Ordinal) && !file.StartsWith("obj/", StringComparison.Ordinal))
            .Select(file => $"{project}/{file}");
    }

    private static string NamespaceOf(string file) =>
        FileNamespace.Of(Path.Combine(RepositoryRoot.Find(), file));

    private static string FolderNamespaceOf(string file) => FileNamespace.OfFolder(file);

    private static bool Covers(string path, string file)
    {
        if (path.EndsWith('/'))
            return file.StartsWith($"{Project}/{path}", StringComparison.Ordinal);

        return file == $"{Project}/{path}";
    }

    private static string ExpectedNamespaceOf(string file)
    {
        foreach (var exception in Exceptions)
        {
            if (Covers(exception.Path, file))
                return exception.Namespace;
        }

        return FolderNamespaceOf(file);
    }

    [Fact]
    public void Namespace_OfEachCoreFile_IsItsFolder()
    {
        var files = Files();

        var wrong = files.Where(file => NamespaceOf(file) != ExpectedNamespaceOf(file))
            .Select(file => $"{file}: {NamespaceOf(file)}, expected {ExpectedNamespaceOf(file)}")
            .ToList();

        Assert.True(files.Count > 300, $"Only {files.Count} files were found. The scan is broken.");
        Assert.True(wrong.Count == 0,
            $"{wrong.Count} files have a namespace that is not their folder:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }

    // The folder Engine holds what only the engine uses. Outside it, only the registration of the services names it.
    [Fact]
    public void Engine_OutsideItsFolder_IsNamedOnlyByTheRegistration()
    {
        var wrong = FilesOf(Project).Concat(FilesOf(Foundation)).Concat(FilesOf(Studio)).Concat(FilesOf(ConsoleHost))
            .Where(file => !file.StartsWith($"{Project}/Engine/", StringComparison.Ordinal))
            .Where(file => file != Registration)
            .Where(UsesEngine)
            .ToList();

        Assert.True(wrong.Count == 0,
            $"{wrong.Count} files use CMiX.Core.Engine. Move what they use to the folder of its subject:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }

    private static bool UsesEngine(string file) => Names(file, @"CMiX\.Core\.Engine");

    // Each folder of Networking names only the folders of its row. The files of the root name each folder.
    [Fact]
    public void Networking_EachFolder_NamesOnlyTheFoldersOfItsRow()
    {
        var wrong = new List<string>();
        var files = FilesOf(Foundation).ToList();

        foreach (var row in NetworkingFolders)
        {
            var others = NetworkingFolders.Select(other => other.Folder)
                .Where(other => other != row.Folder && !row.Names.Contains(other))
                .ToList();
            var ofTheRow = files.Where(file => file.StartsWith($"{Networking}/{row.Folder}/", StringComparison.Ordinal));

            foreach (var file in ofTheRow)
            {
                wrong.AddRange(others
                    .Where(other => NamesFolder(file, other) && !NetworkingExceptions.Contains((file, other)))
                    .Select(other => $"{file} names {other}"));
            }
        }

        var stale = NetworkingExceptions.Where(exception => !NamesFolder(exception.File, exception.Folder))
            .Select(exception => exception.File)
            .ToList();

        var unknown = Directory.GetDirectories(Path.Combine(RepositoryRoot.Find(), Networking))
            .Select(Path.GetFileName)
            .Except(NetworkingFolders.Select(row => row.Folder))
            .ToList();

        Assert.True(unknown.Count == 0, $"Give these folders of Networking a row: {string.Join(", ", unknown)}");

        Assert.True(wrong.Count == 0,
            $"{wrong.Count} files name a folder of Networking that is not in their row:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
        Assert.True(stale.Count == 0,
            $"Take these out of the exceptions, they are not needed:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
    }

    // Only three folders talk to Redis. The other code uses a store, a connection or the live values.
    [Fact]
    public void Redis_InTheCode_IsNamedOnlyByTheFoldersThatTalkToIt()
    {
        var wrong = FilesOf(Project).Concat(FilesOf(Foundation)).Concat(FilesOf(Studio)).Concat(FilesOf(ConsoleHost))
            .Where(file => !RedisFolders.Any(folder => file.StartsWith(folder, StringComparison.Ordinal)))
            .Where(file => Names(file, @"StackExchange\.Redis|\bRedisConnection\b"))
            .ToList();

        Assert.True(wrong.Count == 0,
            $"{wrong.Count} files name StackExchange.Redis or RedisConnection. Use the store or the live values:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }

    // A file of Networking can name another folder with no using: the start of the namespace is its own.
    private static bool NamesFolder(string file, string folder) => Names(file, $@"(?<![\w.]){folder}\.|Networking\.{folder}\b");

    private static bool Names(string file, string pattern) =>
        File.ReadLines(Path.Combine(RepositoryRoot.Find(), file)).Any(line => Regex.IsMatch(line, pattern));

    [Fact]
    public void Exceptions_EveryEntry_IsStillNeeded()
    {
        var files = Files();

        var stale = Exceptions
            .Where(exception => !files.Any(file => Covers(exception.Path, file) && FolderNamespaceOf(file) != exception.Namespace))
            .Select(exception => exception.Path)
            .ToList();

        Assert.True(stale.Count == 0,
            $"Take these out of the exceptions, they are not needed:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
    }
}
