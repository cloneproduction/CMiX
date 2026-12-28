// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One command of the shortcut map.
public sealed class ShortcutEntry : ObservableObject
{
    private readonly ShortcutTable owner;

    internal ShortcutEntry(ShortcutTable owner, string name, string label)
    {
        this.owner = owner;
        Name = name;
        Label = label;
        ResetCommand = new RelayCommand(() => owner.Reset(Name));
    }

    public string Name { get; }

    public string Label { get; }

    public KeyGesture? Gesture
    {
        get => owner.GestureOf(Name);
        set => owner.SetGesture(Name, value);
    }

    public bool IsConflict => owner.IsConflict(Name);

    public string? ConflictText => owner.ConflictTextOf(Name);

    public IRelayCommand ResetCommand { get; }

    private bool isPicked;

    // True when the gesture has the picked key of the drawn keyboard.
    public bool IsPicked
    {
        get => isPicked;
        internal set => SetProperty(ref isPicked, value);
    }

    internal void Refresh()
    {
        OnPropertyChanged(nameof(Gesture));
        OnPropertyChanged(nameof(IsConflict));
        OnPropertyChanged(nameof(ConflictText));
    }
}
