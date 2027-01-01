// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using CMiX.Core.Persistence;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// Reads and writes a settings file as indented JSON. It holds no state.
public static class JsonSettingsFile
{
    private const int ReadAttempts = 3;

    private static readonly TimeSpan ReadPause = TimeSpan.FromMilliseconds(50);

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    // A missing, empty, broken or locked file gives new T(). The Studio must start in every case.
    public static T Load<T>(string path) where T : class, new() => Read<T>(path) ?? new T();

    // Null when the file is missing, empty, broken or locked.
    public static T? Read<T>(string path) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(ReadText(path), Options);
        }
        catch (Exception ex) when (ex is JsonException || IsFileError(ex))
        {
            return null;
        }
    }

    // Another program can lock the file for a moment, for example a virus scanner.
    private static string ReadText(string path)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < ReadAttempts && File.Exists(path))
            {
                Thread.Sleep(ReadPause);
            }
        }
    }

    // Creates the folder when it is missing. A write that fails keeps the old file.
    public static void Save<T>(string path, T value)
    {
        var folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        ProjectSerializer.WriteFile(path, Serialize(value));
    }

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    // True for the errors of a file that can not be read or written, for example a locked file or a bad path.
    public static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException;
}
