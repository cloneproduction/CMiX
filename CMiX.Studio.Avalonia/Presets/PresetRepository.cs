// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Settings;

namespace CMiX.Studio.Avalonia.Presets
{
    // The presets of each filter type: the factory presets and the presets of the user.
    public sealed class PresetRepository
    {
        private readonly FactoryPresets factoryPresets;
        private readonly PresetFiles files;
        private readonly Dictionary<Type, IReadOnlyList<Preset>> presetsByType = new();

        public PresetRepository(FactoryPresets factoryPresets, PresetFiles files)
        {
            this.factoryPresets = factoryPresets;
            this.files = files;
        }

        // A save or a remove changed the presets.
        public event Action? Changed;

        // The presets by name. A type reads its folder once.
        public IReadOnlyList<Preset> For(Type modelType)
        {
            if (!presetsByType.ContainsKey(modelType))
                presetsByType[modelType] = Read(modelType);

            return presetsByType[modelType];
        }

        // The case of the name is ignored.
        public Preset? Find(Type modelType, string? name) =>
            For(modelType).FirstOrDefault(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));

        // True when a preset or a file has the name.
        public bool IsTaken(Type modelType, string name) => Find(modelType, name) != null || files.Exists(modelType, name);

        public bool IsFactory(Preset preset) => factoryPresets.For(preset.Model.GetType()).Contains(preset);

        // False when the file can not be written.
        public bool TrySave(IControlModel model, string name)
        {
            var before = For(model.GetType());
            var preset = Preset.Named(name, (TextureFilterModel)model);
            try
            {
                files.Write(model, name);
            }
            catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
            {
                return false;
            }

            Keep(model.GetType(), before.Append(preset));
            return true;
        }

        // False when the file can not be removed.
        public bool TryRemove(Preset preset)
        {
            try
            {
                files.Remove(preset);
            }
            catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
            {
                return false;
            }

            var modelType = preset.Model.GetType();
            Keep(modelType, For(modelType).Where(other => other != preset));
            return true;
        }

        private void Keep(Type modelType, IEnumerable<Preset> presets)
        {
            presetsByType[modelType] = Sorted(presets);
            Changed?.Invoke();
        }

        // A factory preset wins over a user preset of the same name.
        private IReadOnlyList<Preset> Read(Type modelType) =>
            Sorted(factoryPresets.For(modelType).Concat(files.Read(modelType))
                .DistinctBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase));

        private static IReadOnlyList<Preset> Sorted(IEnumerable<Preset> presets) =>
            presets.OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
