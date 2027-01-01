// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings file of the Studio at one path. A test gives a temp path.
public sealed class StudioSettingsFile
{
    private readonly string shippedPath = string.Empty;

    public StudioSettingsFile(string filePath) => FilePath = filePath;

    // The shipped file gives the first settings of a user who has no file.
    public StudioSettingsFile(string filePath, string shippedPath) : this(filePath) => this.shippedPath = shippedPath;

    public string FilePath { get; }

    private StudioSettings? current;

    private string? lastText;

    // The last settings read or saved. The first call reads the disk.
    public StudioSettings Current => current ??= Load();

    // A missing, empty, broken or locked file falls back to defaults. The Studio must start in every case.
    public StudioSettings Load()
    {
        current = JsonSettingsFile.Load<StudioSettings>(PathToLoad());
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

    // After a write that fails, the next SaveCurrent tries again.
    public void Save(StudioSettings settings)
    {
        current = settings;
        JsonSettingsFile.Save(FilePath, settings);
        lastText = JsonSettingsFile.Serialize(settings);
    }

    // A close with no change touches no disk.
    public void SaveCurrent()
    {
        var text = JsonSettingsFile.Serialize(Current);
        if (text == lastText)
            return;

        try
        {
            JsonSettingsFile.Save(FilePath, Current);
            lastText = text;
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            // A disk that refuses the write throws nothing here. The next call tries again.
        }
    }
}
