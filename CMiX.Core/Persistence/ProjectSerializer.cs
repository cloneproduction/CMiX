// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text;
using System.Text.Json;
using CMiX.Core.Compositing;

namespace CMiX.Core.Persistence;

public static class ProjectSerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new ControlModelJsonConverter(), new ModulatableValueUpgradeJsonConverter() }
    };

    // Options for a project file: asset paths are relative to the folder of the file.
    private static JsonSerializerOptions FileOptions(string path)
    {
        var options = new JsonSerializerOptions(Options);
        options.Converters.Add(new AssetPathJsonConverter(Path.GetDirectoryName(Path.GetFullPath(path)), Options));
        return options;
    }

    public static void Save(ProjectModel model, string path)
    {
        ProjectArchive.Write(path, JsonSerializer.Serialize(model, FileOptions(path)));
    }

    public static void SaveWithPicture(ProjectModel model, string path, byte[] picture)
    {
        ProjectArchive.WriteWithPicture(path, JsonSerializer.Serialize(model, FileOptions(path)), picture);
    }

    // A write that stops in the middle leaves the file as it was.
    public static void WriteFile(string path, string json)
    {
        var tempPath = path + ".tmp";
        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(Encoding.UTF8.GetBytes(json));
            stream.Flush(flushToDisk: true);
        }

        File.Move(tempPath, path, overwrite: true);
    }

    public static ProjectModel Load(string path)
    {
        var json = ProjectArchive.ReadProject(path);
        return JsonSerializer.Deserialize<ProjectModel>(json, FileOptions(path))
            ?? throw new InvalidOperationException("Failed to deserialize project.");
    }
}
