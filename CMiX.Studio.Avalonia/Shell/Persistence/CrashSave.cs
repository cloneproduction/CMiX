// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Threading.Tasks;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Keeps what it can when an exception ends the process: a line in the crash log, the project and the settings.
// The log and the project go into the autosave folder, also when Auto Save is off. Nothing here throws.
public sealed class CrashSave
{
    public const string LogFileName = "cmix-crash.txt";

    private readonly Project _project;
    private readonly StudioSettingsFile _settingsFile;
    private readonly ProjectFile _projectFile;
    private readonly AutoSaveState _autoSaveState;
    private readonly string _tempFolder;
    private readonly int _processId;

    public CrashSave(Project project, StudioSettingsFile settingsFile, ProjectFile projectFile, AutoSaveState autoSaveState,
                     string tempFolder, int processId)
    {
        _project = project;
        _settingsFile = settingsFile;
        _projectFile = projectFile;
        _autoSaveState = autoSaveState;
        _tempFolder = tempFolder;
        _processId = processId;
    }

    // Sends every exception that no code catches, on any thread or in any task, to Handle. The app calls this once.
    public void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Handle(e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Handle(e.Exception);
            e.SetObserved();
        };
    }

    public void Handle(object exception)
    {
        try
        {
            File.AppendAllText(Path.Combine(CreateFolder(), LogFileName), $"{DateTime.Now}: {exception}\n");
        }
        catch
        {
            // The log must never throw during crash handling.
        }

        Save();
    }

    private void Save()
    {
        try
        {
            var projectModel = (ProjectModel)_project.ToModel();
            ProjectSerializer.Save(projectModel, AutoSaveFolder.CrashCopyOf(CreateFolder(), _projectFile.ProjectPath, _processId));
            _settingsFile.SaveCurrent();
        }
        catch
        {
            // The save must never throw during crash handling.
        }
    }

    // Gives the autosave folder. It creates the folder when it is missing.
    private string CreateFolder()
    {
        var folder = AutoSaveFolder.Resolve(_autoSaveState.Folder, _tempFolder);
        Directory.CreateDirectory(folder);
        return folder;
    }
}
