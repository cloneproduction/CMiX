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
        private const string Extension = ".json";

        private readonly string _rootPath;
        private readonly FactoryPresets _factoryPresets;
        private readonly Dictionary<Type, List<Preset>> _cache = new();

        public PresetFiles(string rootPath, FactoryPresets factoryPresets)
        {
            _rootPath = rootPath;
            _factoryPresets = factoryPresets;
        }

        // A name is valid when it is not empty and holds no character that a file name can not hold.
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        // False when a factory preset or a user preset of the type has the name. The case is ignored.
        public bool IsFree(Type modelType, string name) =>
            !_factoryPresets.For(modelType).Concat(CachedFor(modelType))
                .Any(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));

        // The user presets of the model type. The folder is read once. A file that does not parse is skipped.
        public IReadOnlyList<Preset> For(Type modelType) => CachedFor(modelType);

        // Writes the model of the control as a preset. A preset with the same name is overwritten.
        public Preset Save(IControl control, string name)
        {
            if (!IsValidName(name))
                throw new ArgumentException($"The preset name '{name}' is not a valid file name.", nameof(name));

            var model = control.ToModel();
            if (model is ITextureFilterModel filterModel)
                filterModel.PresetName = name;

            var modelType = model.GetType();
            var folder = FolderFor(modelType);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, name + Extension);
            var tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(model, typeof(IControlModel), ProjectSerializer.Options));
            File.Move(tempPath, path, overwrite: true);

            var preset = new Preset(name, model);
            var presets = CachedFor(modelType);
            presets.RemoveAll(cached => string.Equals(cached.Name, name, StringComparison.OrdinalIgnoreCase));
            presets.Add(preset);
            return preset;
        }

        // Deletes the file of the preset and drops it from the cache.
        public void Remove(Preset preset, Type modelType)
        {
            var path = Path.Combine(FolderFor(modelType), preset.Name + Extension);
            if (File.Exists(path))
                File.Delete(path);

            CachedFor(modelType).RemoveAll(cached => string.Equals(cached.Name, preset.Name, StringComparison.OrdinalIgnoreCase));
        }

        private string FolderFor(Type modelType) => Path.Combine(_rootPath, modelType.Name);

        private List<Preset> CachedFor(Type modelType)
        {
            if (!_cache.TryGetValue(modelType, out var presets))
            {
                presets = Read(modelType);
                _cache[modelType] = presets;
            }

            return presets;
        }

        private List<Preset> Read(Type modelType)
        {
            var presets = new List<Preset>();
            var folder = FolderFor(modelType);
            if (!Directory.Exists(folder))
                return presets;

            var factoryNames = _factoryPresets.For(modelType).Select(preset => preset.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var path in Directory.GetFiles(folder, "*" + Extension).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                // A factory preset wins over a user file of the same name. The file stays on disk.
                if (factoryNames.Contains(Path.GetFileNameWithoutExtension(path)))
                    continue;

                var model = ReadModel(path);
                if (model != null && model.GetType() == modelType)
                    presets.Add(new Preset(Path.GetFileNameWithoutExtension(path), model));
            }

            return presets;
        }

        // Null when the file can not be read or does not parse.
        private static IControlModel? ReadModel(string path)
        {
            try
            {
                return JsonSerializer.Deserialize<IControlModel>(File.ReadAllText(path), ProjectSerializer.Options);
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
            {
                return null;
            }
        }
    }
}
