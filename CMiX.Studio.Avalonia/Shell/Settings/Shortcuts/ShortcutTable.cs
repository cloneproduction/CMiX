// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Foundation.Persistence;
using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The settings panel edits the shortcut map with this. Each change goes into the map and into the file.
public sealed class ShortcutTable : ObservableObject
{
    private readonly ShortcutMap map;
    private readonly List<ShortcutEntry> entries = [];

    public ShortcutTable(ShortcutMap map, LanguageWatcher languageWatcher, IKeyboardLanguage keyboardLanguage)
    {
        this.map = map;

        Scopes = map.Names
            .GroupBy(ShortcutMap.ScopeOf)
            .Select(group => new ShortcutScope(group.Key, group.Select(name => new ShortcutEntry(this, name, ShortcutCommands.LabelOf(name))).ToList()))
            .ToList();
        entries.AddRange(Scopes.SelectMany(scope => scope.Entries));

        Keyboard = new ShortcutKeyboard(Scopes, keyboardLanguage);

        ResetAllCommand = new RelayCommand(ResetAll);
        map.PropertyChanged += OnMapChanged;
        map.Saved += OnMapSaved;
        languageWatcher.Changed += (_, _) => RefreshEntries();
    }

    public IReadOnlyList<ShortcutScope> Scopes { get; }

    public ShortcutKeyboard Keyboard { get; }

    public IRelayCommand ResetAllCommand { get; }

    private string? saveError;

    // The message of the last save that failed. Null when the last save worked.
    public string? SaveError
    {
        get => saveError;
        private set => SetProperty(ref saveError, value);
    }

    internal KeyGesture? GestureOf(string name) => map[name];

    internal bool IsConflict(string name) => map.ConflictPartnersOf(name).Count > 0;

    // The labels of the other names with the same gesture that can conflict with this name. Null when there is no conflict.
    internal string? ConflictTextOf(string name)
    {
        var others = map.ConflictPartnersOf(name);
        if (others.Count == 0)
            return null;

        var labels = others.Select(other => UiText.Of(ShortcutCommands.LabelOf(other)));
        return UiText.Format("{0} is also the gesture of {1}.", map[name], string.Join(", ", labels));
    }

    internal void SetGesture(string name, KeyGesture? gesture)
    {
        if (Equals(map[name], gesture))
            return;

        map.Set(name, gesture);
        Save();
    }

    internal void Reset(string name)
    {
        map.Reset(name);
        Save();
    }

    private void ResetAll()
    {
        map.ResetAll();
        Save();
    }

    // A failed save keeps the change in the map. The next good save clears the error.
    private void Save()
    {
        try
        {
            map.Save();
        }
        catch (Exception ex) when (FileErrors.IsFileError(ex))
        {
            SaveError = UiText.Format("The shortcuts are not saved: {0}", ex.Message);
        }
    }

    // After a crash, the save can run on another thread.
    private void OnMapSaved(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
            ClearSaveError();
        else
            Dispatcher.UIThread.Post(ClearSaveError);
    }

    private void ClearSaveError() => SaveError = null;

    private void OnMapChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Item[]")
            RefreshEntries();
    }

    private void RefreshEntries()
    {
        foreach (var entry in entries)
            entry.Refresh();

        Keyboard.Refresh();
    }
}
