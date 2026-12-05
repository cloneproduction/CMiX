// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.UI.Controls.Pickers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The presets of one filter in its list: the current preset, the modified state and the apply.
    // An apply swaps the filter for a new instance. The card of the new instance builds its own selection.
    public sealed partial class PresetSelection : ObservableObject, IDisposable
    {
        private const string FactoryHeader = "Factory";
        private const string UserHeader = "User";

        private readonly IControl control;
        private readonly PrefabManager manager;
        private readonly FactoryPresets factoryPresets;
        private readonly PresetFiles presetFiles;
        private readonly Type modelType;

        [ObservableProperty]
        private bool isModified;

        public PresetSelection(IControl control, PrefabManager manager, FactoryPresets factoryPresets, PresetFiles presetFiles)
        {
            this.control = control;
            this.manager = manager;
            this.factoryPresets = factoryPresets;
            this.presetFiles = presetFiles;
            modelType = control.ToModel().GetType();
            PresetName = (control as TextureFilterBase)?.PresetName;
            Groups = GroupsOf(factoryPresets.For(modelType), presetFiles.For(modelType));
            isModified = ComputeIsModified();
            manager.UndoManager.Changed += OnUndoChanged;
        }

        // Null when the filter was not applied from a preset.
        public string? PresetName { get; }

        // The group Factory and the group User. A group with no preset is left out.
        public IReadOnlyList<PickerGroup> Groups { get; }

        // True when the type of the filter has a preset. The selector shows only then.
        public bool HasPresets => Groups.Count > 0;

        [RelayCommand]
        private void ApplyPreset(Preset preset)
        {
            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, preset));
        }

        public void Dispose() => manager.UndoManager.Changed -= OnUndoChanged;

        private void OnUndoChanged() => IsModified = ComputeIsModified();

        // True when a pin, the Blend or a modulator differs from the preset with the current name.
        private bool ComputeIsModified()
        {
            if (string.IsNullOrEmpty(PresetName))
                return false;

            var preset = Find(PresetName);
            if (preset == null)
                return false;

            return PresetFingerprint.Of(control.ToModel()) != PresetFingerprint.Of(preset.Model);
        }

        // The factory preset with the name, else the user preset with the name, else null.
        private Preset? Find(string name)
        {
            var factory = factoryPresets.For(modelType).FirstOrDefault(preset => preset.Name == name);
            if (factory != null)
                return factory;

            return presetFiles.For(modelType).FirstOrDefault(preset => preset.Name == name);
        }

        private static IReadOnlyList<PickerGroup> GroupsOf(IReadOnlyList<Preset> factory, IReadOnlyList<Preset> user)
        {
            var groups = new List<PickerGroup>();
            if (factory.Count > 0)
                groups.Add(new PickerGroup(FactoryHeader, ItemsOf(factory)));
            if (user.Count > 0)
                groups.Add(new PickerGroup(UserHeader, ItemsOf(user)));
            return groups;
        }

        private static IReadOnlyList<PickerItem> ItemsOf(IReadOnlyList<Preset> presets) =>
            presets.Select(preset => new PickerItem(preset.Name, preset)).ToList();
    }
}
