// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Core;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Language;
using CMiX.UI.Wheel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Presets;

// The preset of one shader: the current preset, the modified state, the apply, the save and the remove.
public sealed partial class ShaderPreset : ObservableObject, IDisposable
{
    // The context of the name of a factory preset in the table of words.
    public const string FactoryContext = "Preset|";

    // Windows keeps these names for its devices, with or without an extension.
    private static readonly Regex WindowsNames = new(@"^(con|prn|aux|nul|com\d|lpt\d) *(\.|$)", RegexOptions.IgnoreCase);

    private readonly TextureShaderBase item;
    private readonly PresetApplier applier;
    private readonly UndoManager undoManager;
    private readonly PresetRepository presets;
    private readonly Type modelType;

    // One group with no header that holds every preset of the type.
    [ObservableProperty]
    private IReadOnlyList<PickerGroup> groups;

    // The text of the name field at the end of the list. It starts in the language of the screen, then it is a text of the user.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    private string newPresetName = UiText.Of("New Preset");

    // The line under the name field that says why a save or a remove failed. Null when there is no warning.
    [ObservableProperty]
    private string? nameWarning;

    public ShaderPreset(TextureShaderBase item, PresetApplier applier, UndoManager undoManager, PresetRepository presets)
    {
        this.item = item;
        this.applier = applier;
        this.undoManager = undoManager;
        this.presets = presets;
        modelType = item.ToModel().GetType();
        groups = ReadGroups();
        presets.Changed += RefreshNames;
        undoManager.Changed += Refresh;
        item.PresetName.PropertyChanged += OnPresetNameChanged;
    }

    public string? PresetName => item.PresetName.Value;

    // Null when the shader has no preset name or when its preset was removed.
    public Preset? CurrentPreset => presets.Find(modelType, PresetName);

    // True when a pin or the Blend differs from the preset with the current name.
    public bool IsModified
    {
        get
        {
            var preset = CurrentPreset;
            if (preset is null)
                return false;

            return !PresetComparer.AreSame(preset.Model, item.ToModel());
        }
    }

    // The preset name, with an asterisk when the shader differs from the preset.
    public string DisplayName
    {
        get
        {
            if (string.IsNullOrEmpty(PresetName))
                return UiText.Of("No preset");

            var name = ShownNameOf(CurrentPreset, PresetName);
            if (IsModified)
                return name + "*";

            return name;
        }
    }

    // False while the name field is empty or holds only spaces.
    public bool CanSave => !string.IsNullOrWhiteSpace(NewPresetName);

    // A factory preset can not be removed.
    public bool CanRemove(Preset preset) => !presets.IsFactory(preset);

    // Reads the name of the shader and compares the shader with its preset again.
    public void Refresh()
    {
        OnPropertyChanged(nameof(CurrentPreset));
        OnPropertyChanged(nameof(DisplayName));
    }

    // Makes the list and the shown name again, after a change of the presets or of the language.
    public void RefreshNames()
    {
        Groups = ReadGroups();
        Refresh();
    }

    // Puts the default name back into the name field and removes the warning.
    public void ResetNewPresetName()
    {
        NewPresetName = UiText.Of("New Preset");
        NameWarning = null;
    }

    // Writes the shader as a user preset with the name and makes it the current preset.
    // False when the name is empty or has a warning, or when the file can not be written: nothing is saved.
    public bool TrySavePreset(string name)
    {
        var trimmed = name.Trim();
        NameWarning = WarningOf(trimmed);
        if (trimmed.Length == 0 || NameWarning is not null)
            return false;

        if (!presets.TrySave(item.ToModel(), trimmed))
        {
            NameWarning = UiText.Of("The preset can not be saved.");
            return false;
        }

        applier.SetPresetName(item, trimmed);
        return true;
    }

    public void ApplyPreset(Preset preset) => applier.ApplyPreset(item, preset);

    // Removes the file of the user preset. When it is the current preset, the shader then has no preset.
    [RelayCommand]
    private void RemovePreset(Preset preset)
    {
        NameWarning = null;
        var isCurrent = preset == CurrentPreset;
        if (!presets.TryRemove(preset))
        {
            NameWarning = UiText.Of("The preset can not be removed.");
            return;
        }

        if (isCurrent)
            applier.SetPresetName(item, null);
    }

    // Applies the preset before or after the current preset in the list. At the first and the last preset a step changes nothing.
    public void StepPreset(double deltaY)
    {
        var all = presets.For(modelType).ToList();
        var index = all.FindIndex(preset => preset == CurrentPreset);
        var next = WheelStepRules.Next(index, all.Count, deltaY);
        if (next != index)
            ApplyPreset(all[next]);
    }

    public void Dispose()
    {
        presets.Changed -= RefreshNames;
        undoManager.Changed -= Refresh;
        item.PresetName.PropertyChanged -= OnPresetNameChanged;
    }

    partial void OnNewPresetNameChanged(string value) => NameWarning = null;

    // Null when the name can be saved.
    private string? WarningOf(string name)
    {
        var invalid = name.IndexOfAny(Path.GetInvalidFileNameChars());
        if (invalid >= 0)
            return UiText.Format("A preset name can not hold \"{0}\".", name[invalid]);

        if (WindowsNames.IsMatch(name))
            return UiText.Format("Windows does not allow the name \"{0}\".", name);

        if (presets.IsTaken(modelType, name) || IsShownInTheList(name))
            return UiText.Format("The preset \"{0}\" exists.", name);

        return null;
    }

    // Two entries of the list never have the same text: 圆点 is the shown name of Dots.
    private bool IsShownInTheList(string name) =>
        presets.For(modelType).Any(preset => string.Equals(ShownNameOf(preset, preset.Name), name, StringComparison.OrdinalIgnoreCase));

    private IReadOnlyList<PickerGroup> ReadGroups()
    {
        var items = presets.For(modelType).Select(preset => new PickerItem(ShownNameOf(preset, preset.Name), preset)).ToList();
        return [new PickerGroup(string.Empty, items)];
    }

    // The name of a factory preset in the language of the screen. A name of the user stays as it is.
    private string ShownNameOf(Preset? preset, string name)
    {
        if (preset is null || !presets.IsFactory(preset))
            return name;

        return UiText.Of(FactoryContext + name);
    }

    private void OnPresetNameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<string>.Value))
            Refresh();
    }
}
