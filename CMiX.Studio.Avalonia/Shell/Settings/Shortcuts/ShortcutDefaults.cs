// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Converters;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The names of the shortcuts and the default gesture of each one.
internal static class ShortcutDefaults
{
    // An empty gesture: the name has no default gesture. A digit key is written D1. The file also accepts "Ctrl+1".
    private static readonly (string Name, string Gesture)[] defaults =
    [
        (ShortcutCommands.EditUndo, "Ctrl+Z"),
        (ShortcutCommands.EditRedo, "Ctrl+Shift+Z"),
        (ShortcutCommands.EditRedoAlt, "Ctrl+Y"),
        (ShortcutCommands.FileNew, "Ctrl+N"),
        (ShortcutCommands.FileOpen, "Ctrl+O"),
        (ShortcutCommands.FileSave, "Ctrl+S"),
        (ShortcutCommands.FileSaveAs, "Ctrl+Shift+S"),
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
        (ShortcutCommands.TreeGroup, "Ctrl+G"),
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
        (ShortcutCommands.PreviewFit, "F"),
        (ShortcutCommands.PreviewFill, "Shift+F"),
        (ShortcutCommands.PreviewZoomIn, "OemPlus"),
        (ShortcutCommands.PreviewZoomOut, "OemMinus"),
        (ShortcutCommands.PreviewZoom100, "NumPad1"),
        (ShortcutCommands.PreviewZoom50, "NumPad2"),
        (ShortcutCommands.PreviewZoom25, "NumPad4"),
        (ShortcutCommands.PreviewZoom200, "Ctrl+NumPad2"),
        (ShortcutCommands.PreviewZoom400, "Ctrl+NumPad4"),
        (ShortcutCommands.PreviewShowPreview, "D0"),
        (ShortcutCommands.PreviewShowOutput1, "D1"),
        (ShortcutCommands.PreviewShowOutput2, "D2"),
        (ShortcutCommands.PreviewShowOutput3, "D3"),
        (ShortcutCommands.PreviewShowOutput4, "D4"),
        (ShortcutCommands.PreviewShowOutput5, "D5"),
        (ShortcutCommands.PreviewShowOutput6, "D6"),
        (ShortcutCommands.PreviewShowOutput7, "D7"),
        (ShortcutCommands.PreviewShowOutput8, "D8"),
        (ShortcutCommands.PreviewShowOutput9, "D9"),
        (ShortcutCommands.PreviewOpenView, "Z"),
        (ShortcutCommands.PreviewShowGuides, "Shift+Alt+Z"),
    ];

    // The defaults of earlier versions. A file that still holds one of them gets the default of now, because the file holds every
    // default since its first save, not only the gestures that the user chose.
    private static readonly (string Name, string Gesture)[] retiredDefaults =
    [
        (ShortcutCommands.ListDuplicate, "Ctrl+D"),
        (ShortcutCommands.ListRename, "F2"),
    ];

    public static IReadOnlyList<string> Names { get; } =
        defaults.Select(entry => entry.Name).Concat(CurveGestureDefaults.All.Select(CurveNameOf)).ToList();

    // Null for a name with no default gesture.
    public static KeyGesture? Of(string name)
    {
        foreach (var (entry, gesture) in defaults)
            if (entry == name)
                return gesture.Length == 0 ? null : KeyGestureToTextConverter.Parse(gesture);

        foreach (var entry in CurveGestureDefaults.All)
            if (CurveNameOf(entry) == name)
                return entry.Gesture;

        return null;
    }

    public static bool IsRetired(string name, KeyGesture? gesture) =>
        gesture is not null
        && retiredDefaults.Any(retired => retired.Name == name && KeyGestureToTextConverter.Parse(retired.Gesture).Equals(gesture));

    // The keys of the curve editor come from EditorCurve, so the editor and the map have one default.
    private static string CurveNameOf(CurveGestureDefault entry) => ShortcutMap.CurveScope + "." + entry.Name;
}
