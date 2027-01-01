// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The folder of the project copies. AutoSaveFolder names the files in it.
public sealed class ProjectCopies
{
    private readonly AutoSaveState _state;
    private readonly string _tempFolder;

    public ProjectCopies(AutoSaveState state, string tempFolder)
    {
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
}
