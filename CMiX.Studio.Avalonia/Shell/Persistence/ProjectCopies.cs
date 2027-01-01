// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The folder of the project copies, and the write of the last session. AutoSaveFolder names the files in it.
public sealed class ProjectCopies
{
    private readonly ProjectSession _session;
    private readonly AutoSaveState _state;
    private readonly string _tempFolder;

    public ProjectCopies(ProjectSession session, AutoSaveState state, string tempFolder)
    {
        _session = session;
        _state = state;
        _tempFolder = tempFolder;
    }

    public string Folder => AutoSaveFolder.Resolve(_state.Folder, _tempFolder);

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
            ProjectSerializer.Save(_session.CaptureProject(), AutoSaveFolder.QuitFile(folder));
        }
        catch
        {
            // A failed write must never stop the close of the window.
        }
    }
}
