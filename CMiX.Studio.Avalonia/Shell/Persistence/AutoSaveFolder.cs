// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Linq;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Gives the folder of the project copies and the names of the files in it.
public static class AutoSaveFolder
{
    public const string CopySuffix = "_autosave";
    public const string CrashSuffix = "_crash";
    public const string QuitFileName = "quit.cmix";
    public const string TempFolderName = "CMiX";

    private const string ProjectExtension = ".cmix";

    // Gives the chosen folder when it exists, else the folder CMiX in the temp folder. It creates no folder.
    public static string Resolve(string? chosenFolder, string tempFolder)
    {
        if (!string.IsNullOrWhiteSpace(chosenFolder) && Directory.Exists(chosenFolder))
            return chosenFolder;

        return Path.Combine(tempFolder, TempFolderName);
    }

    // The copy has the name of the project file, else the id of the process.
    public static string CopyOf(string folder, string? projectPath, int processId)
    {
        if (string.IsNullOrWhiteSpace(projectPath))
            return CopyOfProcess(folder, processId);

        return CopyOfProject(folder, projectPath);
    }

    public static string CopyOfProject(string folder, string projectPath) =>
        Path.Combine(folder, Path.GetFileNameWithoutExtension(projectPath) + CopySuffix + ProjectExtension);

    // The copy of a project that was never saved.
    public static string CopyOfProcess(string folder, int processId) =>
        Path.Combine(folder, processId + CopySuffix + ProjectExtension);

    // True too for the copy of a project whose name has digits only.
    public static bool IsCopyOfProcess(string copyPath) => ProjectNameOf(copyPath).All(char.IsAsciiDigit);

    // The copy of a crash has its own name, so it never replaces the autosave copy.
    public static string CrashCopyOf(string folder, string? projectPath, int processId)
    {
        if (string.IsNullOrWhiteSpace(projectPath))
            return Path.Combine(folder, processId + CrashSuffix + ProjectExtension);

        return Path.Combine(folder, Path.GetFileNameWithoutExtension(projectPath) + CrashSuffix + ProjectExtension);
    }

    // The name of the project in the copy. A project that was never saved has the id of its process.
    public static string ProjectNameOf(string copyPath)
    {
        var name = Path.GetFileNameWithoutExtension(copyPath);
        if (name.EndsWith(CopySuffix, StringComparison.OrdinalIgnoreCase))
            return name[..^CopySuffix.Length];
        if (name.EndsWith(CrashSuffix, StringComparison.OrdinalIgnoreCase))
            return name[..^CrashSuffix.Length];
        return name;
    }

    public static string QuitFile(string folder) => Path.Combine(folder, QuitFileName);

    // Says if the name of the file is the name of a copy, not of a project that the user saved.
    public static bool IsCopy(string path)
    {
        var name = Path.GetFileName(path);
        return name.EndsWith(CopySuffix + ProjectExtension, StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(CrashSuffix + ProjectExtension, StringComparison.OrdinalIgnoreCase)
            || IsQuitFile(name);
    }

    public static bool IsQuitFile(string path) => Path.GetFileName(path).Equals(QuitFileName, StringComparison.OrdinalIgnoreCase);
}
