// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Presets;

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

        // The presets by name. A type reads its folder once, until a save or a remove.
        public IReadOnlyList<Preset> For(Type modelType)
        {
            if (!presetsByType.ContainsKey(modelType))
                presetsByType[modelType] = Read(modelType);

            return presetsByType[modelType];
        }

        // The case of the name is ignored.
        public Preset? Find(Type modelType, string? name) =>
            For(modelType).FirstOrDefault(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));

        public bool IsFactory(Preset preset) => factoryPresets.For(preset.Model.GetType()).Contains(preset);

        public void Save(IControlModel model, string name)
        {
            files.Write(model, name);
            ClearCache(model.GetType());
        }

        public void Remove(Preset preset)
        {
            files.Remove(preset);
            ClearCache(preset.Model.GetType());
        }

        private void ClearCache(Type modelType)
        {
            presetsByType.Remove(modelType);
            Changed?.Invoke();
        }

        // A factory preset wins over a user preset of the same name.
        private IReadOnlyList<Preset> Read(Type modelType) =>
            factoryPresets.For(modelType).Concat(files.Read(modelType))
                .DistinctBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
    }
}
