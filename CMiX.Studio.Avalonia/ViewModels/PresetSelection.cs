// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using CMiX.Core;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Presets;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Wheel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The presets of one filter in its list: the current preset, the modified state, the apply, the save and the remove.
    // An apply changes the filter in place, so the card stays. The selection reads the preset name again after each undo step and each change of the name by a peer.
    public sealed partial class PresetSelection : ObservableObject, IDisposable
    {
        private readonly IControl control;
        private readonly PrefabManager manager;
        private readonly FactoryPresets factoryPresets;
        private readonly PresetFiles presetFiles;
        private readonly Type modelType;

        // The preset that gave presetFingerprint. A new current preset gets a new fingerprint.
        private Preset? fingerprintPreset;
        private string? presetFingerprint;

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

        // The text of the name field at the end of the list.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        private string newPresetName = NewPresetDefaultName;

        // The line under the name field that says why a save was refused. Null when there is no warning.
        [ObservableProperty]
        private string? nameWarning;

        private const string NewPresetDefaultName = "New Preset";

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
            manager.UndoManager.Changed += ReadFilter;
            if (control is TextureFilterBase filter)
                filter.PropertyChanged += OnFilterPropertyChanged;
        }

        // True when the type of the filter has a preset. The selector shows only then.
        public bool HasPresets => Groups.Count > 0;

        // False while the name field is empty or holds only spaces.
        public bool CanSave => !string.IsNullOrWhiteSpace(NewPresetName);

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

        // Puts the default name back into the name field and removes the warning.
        public void ResetNewPresetName()
        {
            NewPresetName = NewPresetDefaultName;
            NameWarning = null;
        }

        // True when the name is a valid file name and no factory preset or user preset has it.
        public bool IsNameAccepted(string name)
        {
            var trimmed = name.Trim();
            return PresetFiles.IsValidName(trimmed) && presetFiles.IsFree(modelType, trimmed);
        }

        // Writes the filter as a user preset with the name and makes it the current preset.
        // A name that is not accepted saves nothing, sets the warning and gives false.
        public bool TrySavePreset(string name)
        {
            var trimmed = name.Trim();
            if (!IsNameAccepted(trimmed))
            {
                NameWarning = WarningOf(trimmed);
                return false;
            }

            presetFiles.Save(control, trimmed);
            ShowPreset(trimmed);
            NameWarning = null;
            return true;
        }

        [RelayCommand]
        private void ApplyPreset(Preset preset)
        {
            if (control is TextureFilterBase filter)
                manager.ApplyPreset(filter, preset);
        }

        // Applies the preset before or after the current preset in the list. At the first and the last preset a step changes nothing.
        public void StepPreset(double deltaY)
        {
            Refresh();
            var presets = Groups.SelectMany(group => group.Items).Select(item => (Preset)item.Value!).ToList();
            var index = presets.FindIndex(preset => preset.Name == PresetName);
            var next = WheelStepRules.Next(index, presets.Count, deltaY);
            if (next >= 0 && next != index)
                ApplyPreset(presets[next]);
        }

        partial void OnNewPresetNameChanged(string value) => NameWarning = null;

        // The warning of a name that is not accepted. An empty name gets no warning: the add button is disabled then.
        private static string? WarningOf(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var invalid = name.IndexOfAny(Path.GetInvalidFileNameChars());
            if (invalid >= 0)
                return $"A preset name can not hold \"{name[invalid]}\".";

            return $"The preset \"{name}\" exists.";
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

        public void Dispose()
        {
            manager.UndoManager.Changed -= ReadFilter;
            if (control is TextureFilterBase filter)
                filter.PropertyChanged -= OnFilterPropertyChanged;
        }

        private void OnFilterPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TextureFilterBase.PresetName))
                ReadFilter();
        }

        private void ReadFilter()
        {
            PresetName = (control as TextureFilterBase)?.PresetName;
            IsModified = ComputeIsModified();
        }

        // Gives the name to the filter and reads the groups and the modified state again.
        private void ShowPreset(string? name)
        {
            if (control is TextureFilterBase filter)
                manager.SetPresetName(filter, name);

            PresetName = name;
            Refresh();
        }

        // True when a pin or the Blend differs from the preset with the current name.
        // A save or a remove on another card can give a new preset with the same name.
        private bool ComputeIsModified()
        {
            var preset = CurrentPreset;
            if (preset == null)
                return false;

            if (!ReferenceEquals(preset, fingerprintPreset))
            {
                fingerprintPreset = preset;
                presetFingerprint = PresetFingerprint.Of(preset.Model);
            }

            return PresetFingerprint.Of(control.ToModel()) != presetFingerprint;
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
