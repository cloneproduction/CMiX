// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Finds the project files of a folder and its subfolders. It opens no file.
public static class ProjectsFolderSearch
{
    // Gives the newest first. An empty path throws too, so no folder gives no project.
    public static IReadOnlyList<FoundProject> Run(string folder)
    {
        try
        {
            return ProjectsIn(folder).OrderByDescending(project => project.SavedAt).ToList();
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            return [];
        }
    }

    private static FileSystemEnumerable<FoundProject> ProjectsIn(string folder)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
        };
        return new FileSystemEnumerable<FoundProject>(new DirectoryInfo(folder).FullName, ToProject, options)
        {
            ShouldIncludePredicate = IsProject,
            ShouldRecursePredicate = (ref FileSystemEntry entry) => !IsLink(ref entry),
        };
    }

    private static FoundProject ToProject(ref FileSystemEntry entry) =>
        new(entry.ToFullPath(), entry.LastWriteTimeUtc.LocalDateTime);

    private static bool IsProject(ref FileSystemEntry entry) =>
        !entry.IsDirectory
        && FileSystemName.MatchesSimpleExpression("*.cmix", entry.FileName)
        && !AutoSaveFolder.IsCopy(entry.FileName.ToString());

    // A link to a parent folder would give each project many times. A folder of a cloud drive can be a ReparsePoint and no link.
    private static bool IsLink(ref FileSystemEntry entry) =>
        entry.Attributes.HasFlag(FileAttributes.ReparsePoint) && HasLinkTarget(entry.ToFileSystemInfo());

    // A folder that gives an error counts as a link, so the search skips it.
    private static bool HasLinkTarget(FileSystemInfo folder)
    {
        try
        {
            return folder.LinkTarget is not null;
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            return true;
        }
    }
}
