// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The command names of the shortcuts, outside the Curve scope. A name is a key of the shortcut file of the user.
public static class ShortcutCommands
{
    public const string EditUndo = "Edit.Undo";
    public const string EditRedo = "Edit.Redo";
    public const string EditRedoAlt = "Edit.RedoAlt";
    public const string FileNew = "File.New";
    public const string FileOpen = "File.Open";
    public const string FileSave = "File.Save";
    public const string FileSaveAs = "File.SaveAs";
    public const string WindowNextPanel = "Window.NextPanel";
    public const string WindowPreviousPanel = "Window.PreviousPanel";
    public const string WindowMaximizeArea = "Window.MaximizeArea";
    public const string TreeFocus = "Tree.Focus";
    public const string TreeInspect = "Tree.Inspect";
    public const string TreeMenu = "Tree.Menu";
    public const string TreeExpand = "Tree.Expand";
    public const string TreeCollapseOthers = "Tree.CollapseOthers";
    public const string TreeExpandBranch = "Tree.ExpandBranch";
    public const string TreeCloseLevel = "Tree.CloseLevel";
    public const string TreeOpenLevel = "Tree.OpenLevel";
    public const string TreeCollapseAll = "Tree.CollapseAll";
    public const string TreeSearch = "Tree.Search";
    public const string TreeClearSearch = "Tree.ClearSearch";
    public const string TreeOpen = "Tree.Open";
    public const string TreeReveal = "Tree.Reveal";
    public const string TreeHide = "Tree.Hide";
    public const string TreeShowAll = "Tree.ShowAll";
    public const string TreeGrab = "Tree.Grab";
    public const string TreeGroup = "Tree.Group";
    public const string ListAdd = "List.Add";
    public const string ListRename = "List.Rename";
    public const string ListRemove = "List.Remove";
    public const string ListDuplicate = "List.Duplicate";
    public const string ListMoveUp = "List.MoveUp";
    public const string ListMoveDown = "List.MoveDown";
    public const string ListMoveToTop = "List.MoveToTop";
    public const string ListMoveToBottom = "List.MoveToBottom";
    public const string ListRemoveEverywhere = "List.RemoveEverywhere";
    public const string ListSavePreset = "List.SavePreset";

    // The labels that the settings tab shows. A name that is not here shows the part after the dot.
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [EditUndo] = "Undo",
        [EditRedo] = "Redo",
        [EditRedoAlt] = "Redo (Alternative)",
        [FileNew] = "New Project",
        [FileOpen] = "Open Project",
        [FileSave] = "Save Project",
        [FileSaveAs] = "Save Project As",
        [WindowNextPanel] = "Next Panel",
        [WindowPreviousPanel] = "Previous Panel",
        [WindowMaximizeArea] = "Maximize the Area",
        [TreeFocus] = "Focus the Tree",
        [TreeMenu] = "Context Menu",
        [TreeExpand] = "Expand or Collapse",
        [TreeCollapseOthers] = "Collapse Others",
        [TreeExpandBranch] = "Expand the Branch",
        [TreeCloseLevel] = "Close One Level",
        [TreeOpenLevel] = "Open One Level",
        [TreeCollapseAll] = "Collapse All",
        [TreeSearch] = "Search",
        [TreeClearSearch] = "Clear the Search",
        [TreeOpen] = "Open",
        [TreeReveal] = "Reveal the Selected Entry",
        [TreeHide] = "Hide or Show",
        [TreeShowAll] = "Show All Entries",
        [TreeGrab] = "Grab the Entry",
        [TreeGroup] = "Group",
        [ListAdd] = "Add",
        [ListRename] = "Rename",
        [ListRemove] = "Remove",
        [ListDuplicate] = "Duplicate",
        [ListMoveUp] = "Move Up",
        [ListMoveDown] = "Move Down",
        [ListMoveToTop] = "Move to Top",
        [ListMoveToBottom] = "Move to Bottom",
        [ListRemoveEverywhere] = "Delete Everywhere",
        [ListSavePreset] = "Save Preset",
        ["Curve.Remove"] = "Remove Point",
        ["Curve.NudgeLeft"] = "Nudge Left",
        ["Curve.NudgeRight"] = "Nudge Right",
        ["Curve.NudgeUp"] = "Nudge Up",
        ["Curve.NudgeDown"] = "Nudge Down",
        ["Curve.Copy"] = "Copy Curve",
        ["Curve.Paste"] = "Paste Curve",
        ["Curve.GridFiner"] = "Finer Grid",
        ["Curve.GridCoarser"] = "Coarser Grid",
    };

    // The labels that are too long for a drawn key. A name that is not here shows its label.
    private static readonly IReadOnlyDictionary<string, string> KeyLabels = new Dictionary<string, string>
    {
        [EditRedoAlt] = "Redo",
        [FileNew] = "New",
        [FileOpen] = "Open File",
        [FileSave] = "Save",
        [FileSaveAs] = "Save As",
        [WindowMaximizeArea] = "Maximize",
        [TreeFocus] = "Focus",
        [TreeMenu] = "Menu",
        [TreeExpand] = "Expand",
        [TreeExpandBranch] = "Expand Branch",
        [TreeCloseLevel] = "Close Level",
        [TreeOpenLevel] = "Open Level",
        [TreeClearSearch] = "Clear Search",
        [TreeReveal] = "Reveal",
        [TreeHide] = "Hide",
        [TreeShowAll] = "Show All",
        [TreeGrab] = "Grab",
        ["Curve.Remove"] = "Remove",
        ["Curve.Copy"] = "Copy",
        ["Curve.Paste"] = "Paste",
    };

    public static string LabelOf(string name)
    {
        if (Labels.TryGetValue(name, out var label))
            return label;

        var dot = name.IndexOf('.');
        return dot < 0 ? name : name[(dot + 1)..];
    }

    // What the shortcuts of a scope do. A scope with a clear name keeps it.
    public static string HeadingOf(string scope) => scope switch
    {
        ShortcutMap.TreeScope => "Find and open",
        ShortcutMap.ListScope => "Change entries",
        ShortcutMap.CurveScope => "Points and grid",
        _ => scope,
    };

    // The short label for a key of the drawn keyboard.
    public static string KeyLabelOf(string name) => KeyLabels.TryGetValue(name, out var label) ? label : LabelOf(name);
}
