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
    // The presets of one filter in its list: the current preset, the modified state, the apply, the save and the remove.
    // An apply swaps the filter for a new instance. The card of the new instance builds its own selection.
    public sealed partial class PresetSelection : ObservableObject, IDisposable
    {
        private readonly IControl control;
        private readonly PrefabManager manager;
        private readonly FactoryPresets factoryPresets;
        private readonly PresetFiles presetFiles;
        private readonly Type modelType;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(DisplayName))]
        private bool isModified;

        // Null when the filter was not applied from a preset.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CurrentPreset))]
        [NotifyPropertyChangedFor(nameof(DisplayName))]
        [NotifyCanExecuteChangedFor(nameof(RemovePresetCommand))]
        private string? presetName;

        // One group with no header that holds every preset by name. Empty when the type has no preset.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPresets))]
        private IReadOnlyList<PickerGroup> groups;

        public PresetSelection(IControl control, PrefabManager manager, FactoryPresets factoryPresets, PresetFiles presetFiles)
        {
            this.control = control;
            this.manager = manager;
            this.factoryPresets = factoryPresets;
            this.presetFiles = presetFiles;
            modelType = control.ToModel().GetType();
            presetName = (control as TextureFilterBase)?.PresetName;
            groups = GroupsOf(factoryPresets.For(modelType), presetFiles.For(modelType));
            isModified = ComputeIsModified();
            manager.UndoManager.Changed += OnUndoChanged;
        }

        // True when the type of the filter has a preset. The selector shows only then.
        public bool HasPresets => Groups.Count > 0;

        // A filter can always be saved as a preset.
        public bool CanSave => true;

        // The factory preset or the user preset with the current name. Null when there is none.
        public Preset? CurrentPreset
        {
            get
            {
                if (string.IsNullOrEmpty(PresetName))
                    return null;

                return Find(PresetName);
            }
        }

        // The preset name, with an asterisk when the filter differs from the preset. No preset when there is no name.
        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(PresetName))
                    return "No preset";

                if (IsModified)
                    return PresetName + "*";

                return PresetName;
            }
        }

        // True for a user preset. A factory preset can not be removed.
        public bool CanRemove(Preset? preset)
        {
            if (preset == null)
                return false;

            return presetFiles.For(modelType).Contains(preset);
        }

        // Reads the presets again, so a save or a remove on another card shows here too.
        public void Refresh()
        {
            Groups = GroupsOf(factoryPresets.For(modelType), presetFiles.For(modelType));
            IsModified = ComputeIsModified();
        }

        // True when the name is a valid file name and no factory preset has it.
        public bool IsNameAccepted(string name)
        {
            var trimmed = name.Trim();
            return PresetFiles.IsValidName(trimmed) && presetFiles.IsFree(modelType, trimmed);
        }

        [RelayCommand]
        private void ApplyPreset(Preset preset)
        {
            manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, preset));
        }

        // Writes the filter as a user preset with the name and makes it the current preset. A name that is not accepted saves nothing.
        [RelayCommand]
        private void SavePreset(string name)
        {
            var trimmed = name.Trim();
            if (!IsNameAccepted(trimmed))
                return;

            presetFiles.Save(control, trimmed);
            ShowPreset(trimmed);
        }

        // Removes the file of the user preset. When it is the current preset, the filter then has no preset.
        [RelayCommand(CanExecute = nameof(CanRemove))]
        private void RemovePreset(Preset preset)
        {
            if (!CanRemove(preset))
                return;

            presetFiles.Remove(preset, modelType);
            if (preset.Name == PresetName)
            {
                ShowPreset(null);
                return;
            }

            Refresh();
        }

        public void Dispose() => manager.UndoManager.Changed -= OnUndoChanged;

        private void OnUndoChanged() => IsModified = ComputeIsModified();

        // Gives the name to the filter and reads the groups and the modified state again.
        private void ShowPreset(string? name)
        {
            if (control is TextureFilterBase filter)
                filter.PresetName = name;

            PresetName = name;
            Refresh();
        }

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
            var all = factory.Concat(user).OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase).ToList();
            if (all.Count == 0)
                return Array.Empty<PickerGroup>();

            return new[] { new PickerGroup(string.Empty, ItemsOf(all)) };
        }

        private static IReadOnlyList<PickerItem> ItemsOf(IReadOnlyList<Preset> presets) =>
            presets.Select(preset => new PickerItem(preset.Name, preset)).ToList();
    }
}
