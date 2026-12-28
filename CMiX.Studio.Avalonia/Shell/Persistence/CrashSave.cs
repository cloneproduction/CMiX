// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Keeps what it can when no code catches an exception: a line in the crash log, the project and the settings.
// The crash log and the project go into the autosave folder, also when Auto Save is off. Nothing here throws.
// An exception on the UI thread also goes to the Log, and the Studio stays open.
public sealed class CrashSave : IDisposable
{
    public const string LogFileName = "cmix-crash.txt";
    public static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(10);

    private readonly Project _project;
    private readonly StudioSettingsFile _settingsFile;
    private readonly ProjectFile _projectFile;
    private readonly AutoSaveState _autoSaveState;
    private readonly Log _log;
    private readonly TimeProvider _time;
    private readonly string _tempFolder;
    private readonly int _processId;
    // Does not keep an exception in memory. The finalizer thread reads it.
    private readonly ConditionalWeakTable<Exception, object> _uiThreadExceptions = new();
    private long? _lastSave;

    public CrashSave(Project project, StudioSettingsFile settingsFile, ProjectFile projectFile, AutoSaveState autoSaveState,
                     Log log, TimeProvider time, string tempFolder, int processId)
    {
        _project = project;
        _settingsFile = settingsFile;
        _projectFile = projectFile;
        _autoSaveState = autoSaveState;
        _log = log;
        _time = time;
        _tempFolder = tempFolder;
        _processId = processId;
    }

    // Listens to every exception that no code catches, on any thread or in any task. The app calls this once.
    public void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
        TaskScheduler.UnobservedTaskException += OnTaskException;
        Dispatcher.UIThread.UnhandledException += OnUiThreadException;
    }

    public void Dispose()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnDomainException;
        TaskScheduler.UnobservedTaskException -= OnTaskException;
        Dispatcher.UIThread.UnhandledException -= OnUiThreadException;
    }

    private void OnDomainException(object sender, UnhandledExceptionEventArgs e) => Handle(e.ExceptionObject);

    // Runs on the finalizer thread. Only the UI thread can read the project.
    private void OnTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        if (!IsFromUiThread(e.Exception))
        {
            WriteCrashLine(e.Exception);
            Dispatcher.UIThread.Post(SaveOncePerInterval);
        }

        e.SetObserved();
    }

    // The dispatcher keeps an error of the UI thread in a task, so .NET reports it again when it cleans the memory.
    private bool IsFromUiThread(AggregateException taskException) =>
        taskException.InnerExceptions.All(exception => _uiThreadExceptions.TryGetValue(exception, out _));

    private void OnUiThreadException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        _uiThreadExceptions.AddOrUpdate(e.Exception, new object());
        AddToLog(e.Exception);
        HandleOncePerInterval(e.Exception);
    }

    private void AddToLog(Exception exception)
    {
        try
        {
            _log.Error(UiText.Format("Unexpected error: {0}", exception.Message));
        }
        catch
        {
            // An error of the Log must not close the Studio.
        }
    }

    // An error that repeats, as in a timer, must not write the project each time.
    private void HandleOncePerInterval(Exception exception)
    {
        if (IsSavedInTheInterval())
            return;

        WriteCrashLine(exception);
        SaveOncePerInterval();
    }

    private void SaveOncePerInterval()
    {
        if (IsSavedInTheInterval())
            return;

        Save();
        _lastSave = _time.GetTimestamp();
    }

    private bool IsSavedInTheInterval() => _lastSave is { } last && _time.GetElapsedTime(last) < SaveInterval;

    public void Handle(object exception)
    {
        WriteCrashLine(exception);
        Save();
    }

    private void WriteCrashLine(object exception)
    {
        try
        {
            File.AppendAllText(Path.Combine(CreateFolder(), LogFileName), $"{DateTime.Now}: {exception}\n");
        }
        catch
        {
            // The log must never throw during crash handling.
        }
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
