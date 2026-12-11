// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CMiX.Core;
using CMiX.Core.Persistence;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Studio.Avalonia.Presets
{
    // Reads and writes the presets of the user: one JSON file per preset in <root>\<ModelName>\<PresetName>.json.
    public sealed class PresetFiles
    {
        private readonly string rootPath;

        public PresetFiles(string rootPath)
        {
            this.rootPath = rootPath;
        }

        public IReadOnlyList<Preset> Read(Type modelType)
        {
            var folder = FolderOf(modelType);
            if (!Directory.Exists(folder))
                return Array.Empty<Preset>();

            return Directory.GetFiles(folder, "*.json")
                .Select(ReadFile)
                .OfType<Preset>()
                .Where(preset => preset.Model.GetType() == modelType)
                .ToList();
        }

        // True also for a file that can not be read.
        public bool Exists(Type modelType, string name) => File.Exists(PathOf(modelType, name));

        public void Write(IControlModel model, string name)
        {
            Directory.CreateDirectory(FolderOf(model.GetType()));
            ProjectSerializer.WriteFile(PathOf(model.GetType(), name), JsonSerializer.Serialize(model, ProjectSerializer.Options));
        }

        public void Remove(Preset preset)
        {
            var path = PathOf(preset.Model.GetType(), preset.Name);
            if (File.Exists(path))
                File.Delete(path);
        }

        private string FolderOf(Type modelType) => Path.Combine(rootPath, modelType.Name);

        private string PathOf(Type modelType, string name) => Path.Combine(FolderOf(modelType), name + ".json");

        // Null when the file is broken: a bad file never stops the Studio.
        private static Preset? ReadFile(string path)
        {
            try
            {
                var model = JsonSerializer.Deserialize<IControlModel>(File.ReadAllText(path), ProjectSerializer.Options);
                return Preset.Named(Path.GetFileNameWithoutExtension(path), (TextureFilterModel)model!);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
