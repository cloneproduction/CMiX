// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Avalonia.Threading;
using CMiX.Foundation.Persistence;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// Saves the settings files when Delay passed after the last change.
public sealed class SettingsSave
{
    public static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    private readonly IReadOnlyList<ISettingsFile> files;
    private readonly Log log;
    private readonly TimeProvider time;
    private readonly HashSet<ISettingsFile> failedFiles = [];

    private ITimer? timer;
    private int timerVersion;
    private bool isAttached;

    public SettingsSave(IReadOnlyList<ISettingsFile> files, Log log, TimeProvider time)
    {
        this.files = files;
        this.log = log;
        this.time = time;
    }

    internal IReadOnlyList<ISettingsFile> Files => files;

    public void Attach()
    {
        if (isAttached)
            return;

        isAttached = true;
        // The save makes the copy of an unread file, and then the file does not count as unread.
        var unreadBeforeSave = files.Where(file => file.IsUnread).ToList();
        SaveAll();
        foreach (var file in files)
            file.Changed += OnFileChanged;

        foreach (var file in files.Where(file => file.IsUnread || unreadBeforeSave.Contains(file)))
            WarnUnread(file);
    }

    public void Detach()
    {
        isAttached = false;
        foreach (var file in files)
            file.Changed -= OnFileChanged;

        StopTimer();
    }

    // A file that fails does not stop the others. The next call tries it again.
    public void SaveAll()
    {
        foreach (var file in files)
            SaveFile(file);
    }

    private void SaveFile(ISettingsFile file)
    {
        try
        {
            file.SaveCurrent();
        }
        catch (Exception ex) when (FileErrors.IsFileError(ex))
        {
            LogFirstFailure(file, ex);
        }
    }

    // One entry per file and session, so the Log does not fill during a show.
    private void LogFirstFailure(ISettingsFile file, Exception ex)
    {
        if (!failedFiles.Add(file))
            return;

        log.Error(UiText.Format("{0} is not saved: {1}", Path.GetFileName(file.FilePath), ex.Message));
    }

    private void WarnUnread(ISettingsFile file)
    {
        var name = Path.GetFileName(file.FilePath);
        log.Warning(UiText.Format("{0} cannot be read. CMiX uses the default settings. The next save keeps a copy of the file.", name));
    }

    private void OnFileChanged(object? sender, EventArgs e)
    {
        StopTimer();
        StartTimer();
    }

    private void StartTimer()
    {
        var version = timerVersion;
        timer = time.CreateTimer(_ => Dispatcher.UIThread.Post(() => OnTimer(version)), null, Delay, Timeout.InfiniteTimeSpan);
    }

    private void StopTimer()
    {
        timerVersion++;
        timer?.Dispose();
        timer = null;
    }

    // A post of a timer that stopped does nothing.
    private void OnTimer(int version)
    {
        if (version != timerVersion)
            return;

        StopTimer();
        SaveAll();
    }
}
