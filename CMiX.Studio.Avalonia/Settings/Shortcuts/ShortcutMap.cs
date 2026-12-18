// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Input;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Converters;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Settings.Shortcuts
{
    // The keyboard shortcuts of the Studio: a command name with its gesture. The part of the name before the first dot is the scope.
    // The XAML binds a gesture with the indexer, for example {Binding Shortcuts[List.Rename]}.
    public sealed class ShortcutMap : ObservableObject
    {
        public const string FileName = "studio-shortcuts.json";

        // The indexer name that a binding listens to.
        private const string IndexerName = "Item[]";

        public static string DefaultPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CMiX", FileName);

        // An empty gesture: the name has no default gesture. A digit key is written D1. The file also accepts "Ctrl+1".
        private readonly (string Name, string Gesture)[] defaults =
        {
            (ShortcutCommands.EditUndo, "Ctrl+Z"),
            (ShortcutCommands.EditRedo, "Ctrl+Shift+Z"),
            (ShortcutCommands.EditRedoAlt, "Ctrl+Y"),
            (ShortcutCommands.FileNew, "Ctrl+N"),
            (ShortcutCommands.FileOpen, "Ctrl+O"),
            (ShortcutCommands.FileSave, "Ctrl+S"),
            (ShortcutCommands.FileSaveAs, "Ctrl+Shift+S"),
            (ShortcutCommands.WindowNextPanel, "Ctrl+Tab"),
            (ShortcutCommands.WindowPreviousPanel, "Ctrl+Shift+Tab"),
            (ShortcutCommands.WindowMaximizeArea, "Ctrl+Space"),
            (ShortcutCommands.TreeFocus, ""),
            (ShortcutCommands.TreeInspect, "Space"),
            (ShortcutCommands.TreeMenu, "W"),
            (ShortcutCommands.TreeExpand, "E"),
            (ShortcutCommands.TreeCollapseOthers, "Alt+E"),
            (ShortcutCommands.TreeExpandBranch, "Shift+E"),
            (ShortcutCommands.TreeCloseLevel, "Q"),
            (ShortcutCommands.TreeOpenLevel, "Shift+Q"),
            (ShortcutCommands.TreeCollapseAll, "Shift+Alt+E"),
            (ShortcutCommands.TreeSearch, "Ctrl+F"),
            (ShortcutCommands.TreeClearSearch, "Alt+F"),
            (ShortcutCommands.TreeOpen, "Enter"),
            (ShortcutCommands.TreeReveal, "F"),
            (ShortcutCommands.TreeHide, "H"),
            (ShortcutCommands.TreeShowAll, "Alt+H"),
            (ShortcutCommands.TreeGrab, "G"),
            (ShortcutCommands.ListAdd, "Shift+A"),
            (ShortcutCommands.ListRename, "Ctrl+R"),
            (ShortcutCommands.ListRemove, "Delete"),
            (ShortcutCommands.ListDuplicate, "Shift+D"),
            (ShortcutCommands.ListMoveUp, "Alt+Up"),
            (ShortcutCommands.ListMoveDown, "Alt+Down"),
            (ShortcutCommands.ListMoveToTop, "Ctrl+Alt+Up"),
            (ShortcutCommands.ListMoveToBottom, "Ctrl+Alt+Down"),
            (ShortcutCommands.ListRemoveEverywhere, ""),
            (ShortcutCommands.ListSavePreset, ""),
        };

        // The defaults of earlier versions. A file that still holds one of them gets the default of now, because the file holds every
        // default since its first save, not only the gestures that the user chose.
        private static readonly (string Name, string Gesture)[] retiredDefaults =
        {
            (ShortcutCommands.ListDuplicate, "Ctrl+D"),
            (ShortcutCommands.ListRename, "F2"),
        };

        // The names of earlier versions. Load gives the gesture of an old name to its new name.
        private static readonly (string Old, string New)[] renamedNames =
        {
            ("Tree.Add", ShortcutCommands.ListAdd),
            ("Tree.Rename", ShortcutCommands.ListRename),
            ("Tree.Remove", ShortcutCommands.ListRemove),
            ("Tree.Duplicate", ShortcutCommands.ListDuplicate),
            ("Tree.MoveUp", ShortcutCommands.ListMoveUp),
            ("Tree.MoveDown", ShortcutCommands.ListMoveDown),
        };

        private readonly Dictionary<string, KeyGesture?> gestures = new();

        public ShortcutMap() : this(DefaultPath)
        {
        }

        // The constructor reads no file. Load reads it.
        public ShortcutMap(string filePath)
        {
            FilePath = filePath;
            Names = defaults.Select(entry => entry.Name)
                .Concat(CurveGestureDefaults.All.Select(entry => CurveNameOf(entry)))
                .ToList();
            foreach (var name in Names)
                gestures[name] = DefaultOf(name);
        }

        public string FilePath { get; }

        public IReadOnlyList<string> Names { get; }

        public IReadOnlyDictionary<string, KeyGesture?> Gestures => gestures;

        // An unknown name gives null.
        public KeyGesture? this[string name] => gestures.TryGetValue(name, out var gesture) ? gesture : null;

        // The keys of these scopes work in every scope.
        private static readonly string[] globalScopes = { "Edit", "File", "Window" };

        private const string TreeScope = "Tree";
        private const string ListScope = "List";
        private const string CurveScope = "Curve";

        // The names whose gesture another name also has, in the same scope or in a global scope.
        public IReadOnlyCollection<string> Conflicts => ConflictsOf(gestures);

        public static bool IsGlobalScope(string scope) => globalScopes.Contains(scope, StringComparer.Ordinal);

        // The other names that have the gesture of this name and can conflict with it, sorted.
        public IReadOnlyList<string> ConflictPartnersOf(string name) => PartnersOf(name, this[name], gestures);

        internal static IReadOnlyCollection<string> ConflictsOf(IEnumerable<KeyValuePair<string, KeyGesture?>> entries)
        {
            var all = entries.ToList();
            return all
                .Where(entry => PartnersOf(entry.Key, entry.Value, all).Count > 0)
                .Select(entry => entry.Key)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        private static IReadOnlyList<string> PartnersOf(string name, KeyGesture? gesture, IEnumerable<KeyValuePair<string, KeyGesture?>> entries)
        {
            if (gesture is null)
                return Array.Empty<string>();

            return entries
                .Where(other => other.Key != name && other.Value is not null && other.Value.Equals(gesture) && CanConflict(name, other.Key))
                .Select(other => other.Key)
                .OrderBy(other => other, StringComparer.Ordinal)
                .ToList();
        }

        // True when the two names are in one scope, one of them is in a global scope, or one is in Tree and the other in List.
        public static bool CanConflict(string name, string other)
        {
            var scope = ScopeOf(name);
            var otherScope = ScopeOf(other);
            return scope == otherScope || IsGlobalScope(scope) || IsGlobalScope(otherScope) || AreTreeAndList(scope, otherScope);
        }

        // The List keys also work in the tree.
        private static bool AreTreeAndList(string scope, string otherScope) =>
            (scope == TreeScope && otherScope == ListScope) || (scope == ListScope && otherScope == TreeScope);

        public static string ScopeOf(string name)
        {
            var dot = name.IndexOf('.');
            return dot < 0 ? name : name[..dot];
        }

        // An unknown name does nothing.
        public void Set(string name, KeyGesture? gesture)
        {
            if (!gestures.ContainsKey(name))
                return;

            gestures[name] = gesture;
            RaiseChanged();
        }

        public void Reset(string name) => Set(name, DefaultOf(name));

        public void ResetAll()
        {
            foreach (var name in Names)
                gestures[name] = DefaultOf(name);

            RaiseChanged();
        }

        // Reads the file. A missing file is written with the defaults. A file that can not be written does not stop the Studio.
        // An unknown name or a gesture that does not parse is ignored, and the default stays.
        // An old name gives its gesture to its new name. When the file also holds the new name, the new name wins.
        public void Load()
        {
            if (!File.Exists(FilePath))
            {
                ResetAll();
                try
                {
                    Save();
                }
                catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
                {
                    // The defaults stay in use.
                }

                return;
            }

            var settings = JsonSettingsFile.Load<ShortcutFile>(FilePath);
            foreach (var name in Names)
                gestures[name] = DefaultOf(name);

            var entries = settings.Shortcuts ?? new Dictionary<string, string>();
            foreach (var (entryName, text) in entries)
            {
                var name = CurrentNameOf(entryName);
                if (name != entryName && entries.ContainsKey(name))
                    continue;

                if (gestures.ContainsKey(name) && !IsRetiredDefault(name, text) && TryParse(text, out var gesture))
                    gestures[name] = gesture;
            }

            RaiseChanged();
        }

        // The new name of an old name. Any other name stays.
        private static string CurrentNameOf(string name)
        {
            foreach (var (old, current) in renamedNames)
                if (old == name)
                    return current;

            return name;
        }

        // The file keeps the D form of a digit key, for example "Ctrl+D1".
        public void Save()
        {
            var settings = new ShortcutFile();
            foreach (var name in Names)
                settings.Shortcuts[name] = gestures[name]?.ToString() ?? string.Empty;

            JsonSettingsFile.Save(FilePath, settings);
        }

        private KeyGesture? DefaultOf(string name)
        {
            foreach (var (entry, gesture) in defaults)
                if (entry == name)
                    return gesture.Length == 0 ? null : KeyGestureToTextConverter.Parse(gesture);

            foreach (var entry in CurveGestureDefaults.All)
                if (CurveNameOf(entry) == name)
                    return entry.Gesture;

            return null;
        }

        // The keys of the curve editor come from EditorCurve, so the editor and the map have one default.
        private static string CurveNameOf(CurveGestureDefault entry) => CurveScope + "." + entry.Name;

        private static bool IsRetiredDefault(string name, string? text) =>
            text is not null && TryParse(text, out var gesture) && gesture is not null
            && retiredDefaults.Any(retired => retired.Name == name && KeyGestureToTextConverter.Parse(retired.Gesture).Equals(gesture));

        private static bool TryParse(string? text, out KeyGesture? gesture)
        {
            gesture = null;
            if (text is null)
                return false;

            if (text.Trim().Length == 0)
                return true;

            try
            {
                gesture = KeyGestureToTextConverter.Parse(text);
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
            {
                return false;
            }
        }

        private void RaiseChanged()
        {
            OnPropertyChanged("Item");
            OnPropertyChanged(IndexerName);
            OnPropertyChanged(nameof(Gestures));
            OnPropertyChanged(nameof(Conflicts));
        }
    }
}
