// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Material.Icons;

namespace CMiX.UI.Themes
{
    // Semantic key to MaterialIconKind or to a path, read by AppIcon. This class holds the generic keys.
    // An application adds its own keys with Register.
    public static class Icons
    {
        private static readonly Dictionary<string, MaterialIconKind> _kinds = new Dictionary<string, MaterialIconKind>
        {
            { "Copy", MaterialIconKind.ContentCopy },
            { "Paste", MaterialIconKind.ContentPaste },
            { "Reset", MaterialIconKind.Restore },
            { "AddTab", MaterialIconKind.TabPlus },
            { "CloseTab", MaterialIconKind.TabRemove },
            { "Edit", MaterialIconKind.Pencil },
            { "Folder", MaterialIconKind.Folder },
            { "Folder_Opened", MaterialIconKind.FolderOpen },
            { "Add", MaterialIconKind.Plus },
            { "Sub", MaterialIconKind.Minus },
            { "Remove", MaterialIconKind.Delete },
            { "Duplicate", MaterialIconKind.ContentDuplicate },
            { "Rename", MaterialIconKind.RenameBox },
            { "Close", MaterialIconKind.Close },
            { "IsChecked", MaterialIconKind.Check },
            { "Maximize", MaterialIconKind.WindowMaximize },
            { "Minimize", MaterialIconKind.WindowMinimize },
            { "Warning", MaterialIconKind.Alert },
            { "Settings", MaterialIconKind.Cog },
            { "New", MaterialIconKind.FilePlusOutline },
            { "Save", MaterialIconKind.ContentSave },
            { "SaveAs", MaterialIconKind.ContentSaveEdit },
            { "Undo", MaterialIconKind.Undo },
            { "Redo", MaterialIconKind.Redo },
            { "Shortcuts", MaterialIconKind.Keyboard },
            { "Menu", MaterialIconKind.Menu },
            { "Play", MaterialIconKind.Play },
            { "Stop", MaterialIconKind.Stop },
            { "Visible", MaterialIconKind.Eye },
            { "NotVisible", MaterialIconKind.EyeOff },
            { "Power", MaterialIconKind.Power },
            { "Update", MaterialIconKind.PowerCycle },
            { "DragHandle", MaterialIconKind.DragHorizontal },
            { "ArrowUp", MaterialIconKind.ArrowUp },
            { "ArrowDown", MaterialIconKind.ArrowDown },
            { "MoveToTop", MaterialIconKind.ArrowCollapseUp },
            { "MoveToBottom", MaterialIconKind.ArrowCollapseDown },
            { "ArrowRight", MaterialIconKind.ArrowRight },
            { "ArrowLeft", MaterialIconKind.ArrowLeft },
            { "Unlinked", MaterialIconKind.CircleMedium },
            { "Search", MaterialIconKind.Magnify },
        };

        public static IReadOnlyDictionary<string, MaterialIconKind> Kinds => _kinds;

        // Semantic key to the path data of a shape that no MaterialIconKind has, in a box of GeometryBox.
        private static readonly Dictionary<string, string> _geometries = new Dictionary<string, string>
        {
            { "Disclosure", "M6.5,8 H17.5 L12,17.5 Z" },
        };

        public const double GeometryBox = 24;

        public static IReadOnlyDictionary<string, string> Geometries => _geometries;

        private static readonly Dictionary<string, Geometry> _parsedGeometries = new Dictionary<string, Geometry>();

        // Parses the path of a key on first use and gives the same geometry after that. An unknown key throws.
        public static Geometry GeometryOf(string key)
        {
            if (_parsedGeometries.TryGetValue(key, out var geometry))
                return geometry;

            geometry = Geometry.Parse(_geometries[key]);
            _parsedGeometries.Add(key, geometry);
            return geometry;
        }

        public static bool Contains(string key) => _kinds.ContainsKey(key) || _geometries.ContainsKey(key);

        // Registering the same key with the same kind again does nothing. A different kind throws.
        public static void Register(string key, MaterialIconKind kind)
        {
            if (_geometries.ContainsKey(key))
                throw new InvalidOperationException($"The icon key '{key}' is already registered as a path.");

            if (_kinds.TryGetValue(key, out var existing))
            {
                if (existing != kind)
                    throw new InvalidOperationException($"The icon key '{key}' is already registered as {existing}.");

                return;
            }

            _kinds.Add(key, kind);
        }
    }
}
