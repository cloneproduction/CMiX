// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// One settings file at one path. A test gives a temp path.
public sealed class SettingsFile<T> : ISettingsFile where T : class, new()
{
    public const string UnreadSuffix = ".unread";

    private readonly string shippedPath = string.Empty;

    public SettingsFile(string filePath) => FilePath = filePath;

    // The shipped file gives the first settings of a user who has no file.
    public SettingsFile(string filePath, string shippedPath) : this(filePath) => this.shippedPath = shippedPath;

    public string FilePath { get; }

    // True when the file exists, the last load could not read it, and no copy of it exists yet.
    public bool IsUnread { get; private set; }

    public event EventHandler? Changed;

    // Raised after a write that works, on the thread of the write.
    public event EventHandler? Saved;

    private T? current;

    private string? lastText;

    // The last settings read or saved. The first call reads the disk.
    public T Current => current ??= Load();

    // A missing, empty, broken or locked file falls back to defaults. The Studio must start in every case.
    public T Load()
    {
        var read = JsonSettingsFile.Read<T>(PathToLoad());
        IsUnread = read is null && File.Exists(FilePath);
        current = read ?? new T();
        lastText = JsonSettingsFile.Serialize(current);
        return current;
    }

    // Copies the shipped file when the user has no file. A copy that fails gives the path of the shipped file.
    private string PathToLoad()
    {
        if (File.Exists(FilePath) || !File.Exists(shippedPath))
            return FilePath;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.Copy(shippedPath, FilePath);
            return FilePath;
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            return shippedPath;
        }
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

    // A close with no change touches no disk. A write that fails throws, and the next call tries again.
    public void SaveCurrent()
    {
        if (JsonSettingsFile.Serialize(Current) != lastText)
            Write(Current);
    }

    private void Write(T settings)
    {
        lastText = null;
        KeepUnreadFile();
        JsonSettingsFile.Save(FilePath, settings);
        lastText = JsonSettingsFile.Serialize(settings);
        Saved?.Invoke(this, EventArgs.Empty);
    }

    // A copy that fails throws, so the write does not replace the only copy of the file.
    private void KeepUnreadFile()
    {
        if (IsUnread && File.Exists(FilePath))
            File.Copy(FilePath, FilePath + UnreadSuffix, overwrite: true);

        IsUnread = false;
    }
}
