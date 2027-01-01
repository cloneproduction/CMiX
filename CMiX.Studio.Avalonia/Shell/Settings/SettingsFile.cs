// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// One settings file at one path. A test gives a temp path.
public sealed class SettingsFile<T> : ISettingsFile where T : class, new()
{
    public const string UnreadSuffix = ".unread";

    private readonly Func<T?> firstSettings;

    public SettingsFile(string filePath) : this(filePath, () => null)
    {
    }

    // firstSettings gives a new object at each call, for a user who has no file. Null gives the defaults.
    public SettingsFile(string filePath, Func<T?> firstSettings)
    {
        FilePath = filePath;
        this.firstSettings = firstSettings;
    }

    public string FilePath { get; }

    // True when the file exists, the last load could not read it, and no copy of it exists yet.
    public bool IsUnread { get; private set; }

    public event EventHandler? Changed;

    // Raised after a write that works, on the thread of the write.
    public event EventHandler? Saved;

    private T? current;

    private string? lastText;

    // The text of the first settings, from a load that found no file to the first write that works. Else null.
    private string? firstText;

    private bool wasMissing;

    // The last settings read or saved. The first call reads the disk.
    public T Current => current ??= Load();

    // An empty, broken or locked file gives the defaults. The Studio must start in every case.
    public T Load()
    {
        var read = JsonSettingsFile.Read<T>(FilePath);
        IsUnread = read is null && File.Exists(FilePath);
        wasMissing = read is null && !IsUnread;
        if (wasMissing)
            return LoadFirstSettings();

        current = read ?? new T();
        lastText = JsonSettingsFile.Serialize(current);
        firstText = null;
        return current;
    }

    // While the file is missing, the next SaveCurrent writes the first settings, also with no change. It does not write the defaults.
    private T LoadFirstSettings()
    {
        var first = firstSettings();
        current = first ?? new T();
        firstText = JsonSettingsFile.Serialize(current);
        lastText = first is null ? firstText : null;
        return current;
    }

    public void Change(Action<T> change)
    {
        change(Current);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // After a write that fails, the next SaveCurrent tries again.
    public void Save(T settings)
    {
        // Only a load finds a file that cannot be read.
        if (current is null)
            Load();

        current = settings;
        Write(settings);
    }

    // A close with no change keeps a file that appeared after the load. A write that fails throws, and the next call tries again.
    public void SaveCurrent()
    {
        var text = JsonSettingsFile.Serialize(Current);
        if (text == lastText || (text == firstText && File.Exists(FilePath)))
            return;

        Write(Current);
    }

    private void Write(T settings)
    {
        lastText = null;
        KeepUnreadFile();
        JsonSettingsFile.Save(FilePath, settings);
        lastText = JsonSettingsFile.Serialize(settings);
        firstText = null;
        wasMissing = false;
        Saved?.Invoke(this, EventArgs.Empty);
    }

    // A copy that fails throws, so the write does not replace the only copy of the file.
    private void KeepUnreadFile()
    {
        if ((IsUnread || wasMissing) && File.Exists(FilePath))
            File.Copy(FilePath, FilePath + UnreadSuffix, overwrite: true);

        IsUnread = false;
    }
}
