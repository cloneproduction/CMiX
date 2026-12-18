// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Settings.Shortcuts
{
    // The settings panel edits the shortcut map with this. Each change goes into the map and into the file.
    public sealed class ShortcutTable : ObservableObject
    {
        private readonly ShortcutMap map;
        private readonly List<ShortcutEntry> entries = new();

        public ShortcutTable(ShortcutMap map)
        {
            this.map = map;

            Scopes = map.Names
                .GroupBy(ShortcutMap.ScopeOf)
                .Select(group => new ShortcutScope(group.Key, group.Select(name => new ShortcutEntry(this, name, ShortcutCommands.LabelOf(name))).ToList()))
                .ToList();
            entries.AddRange(Scopes.SelectMany(scope => scope.Entries));

            ResetAllCommand = new RelayCommand(ResetAll);
            map.PropertyChanged += OnMapChanged;
        }

        public IReadOnlyList<ShortcutScope> Scopes { get; }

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

            return $"{map[name]} is also the gesture of {string.Join(", ", others.Select(ShortcutCommands.LabelOf))}.";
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
                SaveError = null;
            }
            catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
            {
                SaveError = $"The shortcuts are not saved: {ex.Message}";
            }
        }

        private void OnMapChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "Item[]")
                return;

            foreach (var entry in entries)
                entry.Refresh();
        }
    }
}
