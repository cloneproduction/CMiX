// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.UI.Controls.Pickers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The presets of one filter in its list: the current preset, the modified state, the apply, the save and the remove.
    // An apply swaps the filter for a new instance. The card of the new instance builds its own selection.
    public sealed partial class PresetSelection : ObservableObject, IDisposable
    {
        private const string FactoryHeader = "Factory";
        private const string UserHeader = "User";

        private readonly IControl control;
        private readonly PrefabManager manager;
        private readonly FactoryPresets factoryPresets;
        private readonly PresetFiles presetFiles;
        private readonly IPresetRemovePrompt removePrompt;
        private readonly Type modelType;

        [ObservableProperty]
        private bool isModified;

        // Null when the filter was not applied from a preset.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanRemove))]
        [NotifyPropertyChangedFor(nameof(CurrentPreset))]
        [NotifyCanExecuteChangedFor(nameof(RemovePresetCommand))]
        private string? presetName;

        // The group Factory and the group User. A group with no preset is left out.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPresets))]
        private IReadOnlyList<PickerGroup> groups;

        public PresetSelection(IControl control, PrefabManager manager, FactoryPresets factoryPresets, PresetFiles presetFiles,
                               IPresetRemovePrompt removePrompt)
        {
            this.control = control;
            this.manager = manager;
            this.factoryPresets = factoryPresets;
            this.presetFiles = presetFiles;
            this.removePrompt = removePrompt;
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
        public Preset? CurrentPreset => string.IsNullOrEmpty(PresetName) ? null : Find(PresetName);

        // True when the current preset is a user preset.
        public bool CanRemove => UserPreset() != null;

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

        // Asks the user, then deletes the file of the current user preset. The filter then has no preset.
        [RelayCommand(CanExecute = nameof(CanRemove))]
        private async Task RemovePresetAsync()
        {
            var preset = UserPreset();
            if (preset == null)
                return;

            if (!await removePrompt.AskAsync(preset.Name))
                return;

            presetFiles.Remove(preset, modelType);
            ShowPreset(null);
        }

        public void Dispose() => manager.UndoManager.Changed -= OnUndoChanged;

        private void OnUndoChanged() => IsModified = ComputeIsModified();

        // Gives the name to the filter and reads the groups and the modified state again.
        private void ShowPreset(string? name)
        {
            if (control is TextureFilterBase filter)
                filter.PresetName = name;

            PresetName = name;
            Groups = GroupsOf(factoryPresets.For(modelType), presetFiles.For(modelType));
            IsModified = ComputeIsModified();
        }

        // The user preset with the current name. Null when the current preset is a factory preset or there is none.
        private Preset? UserPreset()
        {
            if (string.IsNullOrEmpty(PresetName))
                return null;

            return presetFiles.For(modelType).FirstOrDefault(preset => preset.Name == PresetName);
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
