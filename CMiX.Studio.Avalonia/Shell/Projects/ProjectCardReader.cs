// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Reads the project files for the cards. Each drive has its own limit, so a drive that does not answer holds only its own cards.
public sealed class ProjectCardReader
{
    public const int ReadsPerDrive = 4;

    private readonly Func<string, ProjectCardFile?> read;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> drives = new(StringComparer.OrdinalIgnoreCase);

    public ProjectCardReader() : this(Read) { }

    internal ProjectCardReader(Func<string, ProjectCardFile?> read) => this.read = read;

    public async Task<ProjectCardFile?> ReadAsync(string path)
    {
        var drive = drives.GetOrAdd(Path.GetPathRoot(path) ?? string.Empty, _ => new SemaphoreSlim(ReadsPerDrive));
        await drive.WaitAsync();
        try
        {
            // A dead drive can hold a thread for a long time, so the read has its own thread, not one of the pool.
            return await Task.Factory.StartNew(() => read(path), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        finally
        {
            drive.Release();
        }
    }

    private static ProjectCardFile? Read(string path)
    {
        // File.Exists is false for an invalid path, and FileInfo throws.
        var file = File.Exists(path) ? new FileInfo(path) : null;
        return file is { Exists: true } ? new ProjectCardFile(file.LastWriteTime, ReadPictureOrNull(path)) : null;
    }

    // The open of the project gives the error of a broken file.
    private static byte[]? ReadPictureOrNull(string path)
    {
        try
        {
            return ProjectArchive.ReadPicture(path);
        }
        catch (Exception ex) when (ex is InvalidDataException || JsonSettingsFile.IsFileError(ex))
        {
            return null;
        }
    }
}
