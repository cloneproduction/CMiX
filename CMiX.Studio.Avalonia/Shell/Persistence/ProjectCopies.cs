// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CMiX.Core.Persistence;
using CMiX.Foundation.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The folder of the project copies, and the write of the last session. ProjectCopyNames names the files in it.
public sealed class ProjectCopies
{
    public const string TempFolderName = "CMiX";

    private readonly ProjectSession _session;
    private readonly AutoSaveState _state;
    private readonly string _tempFolder;

    public ProjectCopies(ProjectSession session, AutoSaveState state, string tempFolder)
    {
        _session = session;
        _state = state;
        _tempFolder = tempFolder;
    }

    // The chosen folder when it exists, else the folder CMiX in the temp folder. It makes no folder.
    public string Folder
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_state.Folder) && Directory.Exists(_state.Folder))
                return _state.Folder;

            return Path.Combine(_tempFolder, TempFolderName);
        }
    }

    // Gives the folder. It makes the folder when it is missing.
    public string CreateFolder()
    {
        var folder = Folder;
        Directory.CreateDirectory(folder);
        return folder;
    }

    // Keeps the project for RecoverLastSession. The caller closes the window next, so it writes on this thread.
    public void WriteLastSession()
    {
        try
        {
            var folder = CreateFolder();
            ProjectSerializer.Save(_session.CaptureProject(), ProjectCopyNames.QuitFile(folder));
        }
        catch
        {
            // A failed write must never stop the close of the window.
        }
    }

    // The newest copy of Auto Save or of a crash, when it is newer than the last session. Null: none. It opens no file.
    public FoundProject? FindNewestCopy()
    {
        try
        {
            return NewestCopyIn(Folder);
        }
        catch (Exception ex) when (FileErrors.IsFileError(ex))
        {
            return null;
        }
    }

    // True too when the file of the project is gone or cannot be read.
    public static bool IsNewerThan(FoundProject copy, string projectPath)
    {
        try
        {
            return !File.Exists(projectPath) || copy.SavedAt > File.GetLastWriteTime(projectPath);
        }
        catch (Exception ex) when (FileErrors.IsFileError(ex))
        {
            return true;
        }
    }

    private static FoundProject? NewestCopyIn(string folder)
    {
        var copies = CopiesIn(folder);
        var lastSession = copies.Find(copy => ProjectCopyNames.IsQuitFile(copy.Path));
        return copies
            .Where(copy => lastSession is null || copy.SavedAt > lastSession.SavedAt)
            .MaxBy(copy => copy.SavedAt);
    }

    private static List<FoundProject> CopiesIn(string folder) =>
        new DirectoryInfo(folder).EnumerateFiles().Where(file => ProjectCopyNames.IsCopy(file.Name))
            .Select(file => new FoundProject(file.FullName, file.LastWriteTime))
            .ToList();
}
