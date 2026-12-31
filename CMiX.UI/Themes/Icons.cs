// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Media;
using CMiX.UI.Controls.Curves;
using Material.Icons;

namespace CMiX.UI.Themes;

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
        { "Swap", MaterialIconKind.SwapHorizontal },
        { "Pause", MaterialIconKind.Pause },
        { "Pin", MaterialIconKind.Pin },
        { "Remove", MaterialIconKind.Delete },
        { "Duplicate", MaterialIconKind.ContentDuplicate },
        { "Rename", MaterialIconKind.RenameBox },
        { "Close", MaterialIconKind.Close },
        { "IsChecked", MaterialIconKind.Check },
        { "Maximize", MaterialIconKind.WindowMaximize },
        { "Restore", MaterialIconKind.WindowRestore },
        { "SplitVertical", MaterialIconKind.ViewSplitVertical },
        { "SplitHorizontal", MaterialIconKind.ViewSplitHorizontal },
        { "JoinLeft", MaterialIconKind.ArrowCollapseLeft },
        { "JoinRight", MaterialIconKind.ArrowCollapseRight },
        { "JoinUp", MaterialIconKind.ArrowCollapseUp },
        { "JoinDown", MaterialIconKind.ArrowCollapseDown },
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
        { "Trigger", MaterialIconKind.Flash },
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
        { "AlignLeft", MaterialIconKind.FormatAlignLeft },
        { "AlignCenter", MaterialIconKind.FormatAlignCenter },
        { "AlignRight", MaterialIconKind.FormatAlignRight },
        { "AlignJustify", MaterialIconKind.FormatAlignJustify },
        { "AnchorTopLeft", MaterialIconKind.ArrowTopLeft },
        { "AnchorTop", MaterialIconKind.ArrowUp },
        { "AnchorTopRight", MaterialIconKind.ArrowTopRight },
        { "AnchorLeft", MaterialIconKind.ArrowLeft },
        { "AnchorCenter", MaterialIconKind.CircleSmall },
        { "AnchorRight", MaterialIconKind.ArrowRight },
        { "AnchorBottomLeft", MaterialIconKind.ArrowBottomLeft },
        { "AnchorBottom", MaterialIconKind.ArrowDown },
        { "AnchorBottomRight", MaterialIconKind.ArrowBottomRight },
        { "Bold", MaterialIconKind.FormatBold },
        { "Italic", MaterialIconKind.FormatItalic },
        { "CurveSmooth", MaterialIconKind.VectorCurve },
        { "CurveCorner", MaterialIconKind.VectorPolyline },
        { "CurveHold", MaterialIconKind.SquareWave },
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

    // The geometry of a key, parsed on first use and once. An unknown key throws.
    public static Geometry GeometryOf(string key)
    {
        if (_parsedGeometries.TryGetValue(key, out var parsed))
            return parsed;

        var geometry = Geometry.Parse(_geometries[key]);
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

    // The path is in a box of GeometryBox and has the even odd fill rule. The same path again does nothing. A different path throws.
    public static void Register(string key, string path)
    {
        if (_kinds.TryGetValue(key, out var kind))
            throw new InvalidOperationException($"The icon key '{key}' is already registered as {kind}.");

        if (_geometries.TryGetValue(key, out var existing))
        {
            if (existing != path)
                throw new InvalidOperationException($"The icon key '{key}' is already registered as another path.");

            return;
        }

        _geometries.Add(key, path);
    }

    // A value, for example an enum value, to the key of its icon.
    private static readonly Dictionary<object, string> _valueKeys = new Dictionary<object, string>
    {
        { CurvePointShape.Smooth, "CurveSmooth" },
        { CurvePointShape.Corner, "CurveCorner" },
        { CurvePointShape.Hold, "CurveHold" },
    };

    // Registering the same value with the same key again does nothing. A different key or an unknown key throws.
    public static void RegisterValue(object value, string key)
    {
        if (!Contains(key))
            throw new InvalidOperationException($"The icon key '{key}' is not registered.");

        if (_valueKeys.TryGetValue(value, out var existing))
        {
            if (existing != key)
                throw new InvalidOperationException($"The value '{value}' already has the icon key '{existing}'.");

            return;
        }

        _valueKeys.Add(value, key);
    }

    // Gives each enum value its own key, the enum name and the value name, for example MeshType.Plane.
    public static void RegisterValues<TEnum>(IReadOnlyDictionary<TEnum, MaterialIconKind> kinds) where TEnum : struct, Enum
    {
        foreach (var pair in kinds)
        {
            var key = $"{typeof(TEnum).Name}.{pair.Key}";
            Register(key, pair.Value);
            RegisterValue(pair.Key, key);
        }
    }

    public static bool HasValueIcon(object value) => _valueKeys.ContainsKey(value);

    // The icon key of a value. An unknown value throws.
    public static string KeyOfValue(object value) => _valueKeys[value];
}
