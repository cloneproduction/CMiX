// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

#nullable enable

using System.IO.Compression;

namespace CMiX.Core.Persistence;

// The .cmix file: a ZIP with the project as JSON and its picture. A file from before the ZIP is the JSON alone.
public static class ProjectArchive
{
    private const string ProjectEntry = "project.json";
    private const string PictureEntry = "preview.png";

    public static void Write(string path, string json) =>
        WriteArchive(path, archive => AddProject(archive, json));

    public static void WriteWithPicture(string path, string json, byte[] picture) =>
        WriteArchive(path, archive =>
        {
            AddProject(archive, json);
            AddPicture(archive, picture);
        });

    public static string ReadProject(string path)
    {
        using var file = OpenShared(path);
        using var archive = OpenArchive(file);
        if (archive == null)
            return ReadText(file);

        var entry = archive.GetEntry(ProjectEntry)
            ?? throw new InvalidDataException($"The project file has no {ProjectEntry}: {path}");
        using var content = entry.Open();
        return ReadText(content);
    }

    // Gives null when the file has no picture.
    public static byte[]? ReadPicture(string path)
    {
        using var file = OpenShared(path);
        using var archive = OpenArchive(file);
        using var content = archive?.GetEntry(PictureEntry)?.Open();
        if (content == null)
            return null;

        using var picture = new MemoryStream();
        content.CopyTo(picture);
        return picture.ToArray();
    }

    // A write that stops in the middle leaves the file as it was.
    private static void WriteArchive(string path, Action<ZipArchive> addEntries)
    {
        var tempPath = path + ".tmp";
        using (var file = File.Create(tempPath))
        using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
            addEntries(archive);
        ReplaceFile(tempPath, path);
    }

    private static void AddProject(ZipArchive archive, string json)
    {
        using var writer = new StreamWriter(archive.CreateEntry(ProjectEntry).Open());
        writer.Write(json);
    }

    // A PNG is compressed already.
    private static void AddPicture(ZipArchive archive, byte[] picture)
    {
        using var content = archive.CreateEntry(PictureEntry, CompressionLevel.NoCompression).Open();
        content.Write(picture);
    }

    private static void ReplaceFile(string tempPath, string path)
    {
        try
        {
            File.Move(tempPath, path, overwrite: true);
        }
        catch (UnauthorizedAccessException) when (File.Exists(path))
        {
            // A reader has the file open. Without ignoreMetadataErrors, a team folder refuses the replace.
            File.Replace(tempPath, path, null, ignoreMetadataErrors: true);
        }
    }

    // A save can replace the file during the read.
    private static FileStream OpenShared(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    // Gives null when the file is not a ZIP.
    private static ZipArchive? OpenArchive(FileStream file)
    {
        if (!StartsAsZip(file))
            return null;
        return new ZipArchive(file, ZipArchiveMode.Read);
    }

    private static bool StartsAsZip(FileStream file)
    {
        Span<byte> start = stackalloc byte[2];
        file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        file.Position = 0;
        return start.SequenceEqual("PK"u8);
    }

    private static string ReadText(Stream content)
    {
        using var reader = new StreamReader(content);
        return reader.ReadToEnd();
    }
}
