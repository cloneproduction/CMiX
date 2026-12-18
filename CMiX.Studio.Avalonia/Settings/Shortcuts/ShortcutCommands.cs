// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings.Shortcuts
{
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
            [EditRedoAlt] = "Redo (alternative)",
            [FileNew] = "New project",
            [FileOpen] = "Open project",
            [FileSave] = "Save project",
            [FileSaveAs] = "Save project as",
            [WindowNextPanel] = "Next panel",
            [WindowPreviousPanel] = "Previous panel",
            [WindowMaximizeArea] = "Maximize the area",
            [TreeFocus] = "Focus the tree",
            [TreeMenu] = "Context menu",
            [TreeExpand] = "Expand or collapse",
            [TreeCollapseOthers] = "Collapse others",
            [TreeExpandBranch] = "Expand the branch",
            [TreeCloseLevel] = "Close one level",
            [TreeOpenLevel] = "Open one level",
            [TreeCollapseAll] = "Collapse all",
            [TreeSearch] = "Search",
            [TreeClearSearch] = "Clear the search",
            [TreeOpen] = "Open",
            [TreeReveal] = "Reveal the selected entry",
            [TreeHide] = "Hide or show",
            [TreeShowAll] = "Show all entries",
            [TreeGrab] = "Grab the entry",
            [ListAdd] = "Add",
            [ListRename] = "Rename",
            [ListRemove] = "Remove",
            [ListDuplicate] = "Duplicate",
            [ListMoveUp] = "Move up",
            [ListMoveDown] = "Move down",
            [ListMoveToTop] = "Move to top",
            [ListMoveToBottom] = "Move to bottom",
            [ListRemoveEverywhere] = "Delete everywhere",
            [ListSavePreset] = "Save preset",
            ["Curve.Remove"] = "Remove point",
            ["Curve.NudgeLeft"] = "Nudge left",
            ["Curve.NudgeRight"] = "Nudge right",
            ["Curve.NudgeUp"] = "Nudge up",
            ["Curve.NudgeDown"] = "Nudge down",
            ["Curve.Copy"] = "Copy curve",
            ["Curve.Paste"] = "Paste curve",
            ["Curve.GridFiner"] = "Finer grid",
            ["Curve.GridCoarser"] = "Coarser grid",
        };

        public static string LabelOf(string name)
        {
            if (Labels.TryGetValue(name, out var label))
                return label;

            var dot = name.IndexOf('.');
            return dot < 0 ? name : name[(dot + 1)..];
        }
    }
}
