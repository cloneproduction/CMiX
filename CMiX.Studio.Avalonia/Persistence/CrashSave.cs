// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Threading.Tasks;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Settings;

namespace CMiX.Studio.Avalonia.Persistence
{
    // Keeps what it can when an exception ends the process: a line in the crash log, the project and the settings.
    // The files go into the folder that the constructor gets. Nothing here throws.
    public sealed class CrashSave
    {
        public const string LogFileName = "cmix-crash.txt";
        public const string ProjectFileName = "cmix-emergency.cmix";

        private readonly Project _project;
        private readonly StudioSettingsFile _settingsFile;
        private readonly string _folder;

        public CrashSave(Project project, StudioSettingsFile settingsFile, string folder)
        {
            _project = project;
            _settingsFile = settingsFile;
            _folder = folder;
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
                File.AppendAllText(Path.Combine(_folder, LogFileName), $"{DateTime.Now}: {exception}\n");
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
                ProjectSerializer.Save(projectModel, Path.Combine(_folder, ProjectFileName));
                _settingsFile.SaveCurrent();
            }
            catch
            {
                // The save must never throw during crash handling.
            }
        }
    }
}
