// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Language;
using CMiX.UI.Menus;

namespace CMiX.UI.Areas.Menus;

// The Area menu, with the words of Blender. An edge opens it, and every area has it in its context menu. It is built when it opens, so its words follow the tree.
internal static class MenuArea
{
    public const string EntryId = "area";
    public const string SplitVerticalId = "area.split-vertical";
    public const string SplitHorizontalId = "area.split-horizontal";
    public const string JoinFirstId = "area.join-first";
    public const string JoinSecondId = "area.join-second";
    public const string SwapId = "area.swap";
    public const string MaximizeId = "area.maximize";
    public const string CloseId = "area.close";

    public static string Title => UiText.Of("Area");

    // The entries of one area. A null entry is a line.
    internal static List<MenuAction?> AreaEntries(PanelAreas panel, AreaLeaf area)
    {
        var tree = panel.Tree!;
        return
        [
            VerticalSplitEntry(panel, area),
            HorizontalSplitEntry(panel, area),
            null,
            new MenuAction(MaximizeId, UiText.Of("Toggle Maximize Area"), "Maximize", () => tree.ToggleMaximizeArea(area)) { Gesture = panel.MaximizeGesture },
            new MenuAction(CloseId, UiText.Of("Close Area"), "Close", () => tree.CloseArea(area)) { CanRun = tree.CanClose(area), ReplacesData = true },
        ];
    }

    // The entries of an edge. The split entries split the area under the pointer. A join grows the kept area in the direction of its word.
    internal static List<MenuAction?> EdgeEntries(PanelAreas panel, AreaSplit split)
    {
        var tree = panel.Tree!;
        var axis = SplitDirectionAxis.Of(split.Direction);
        var growFirst = axis.JoinFirstWord;
        var growSecond = axis.JoinSecondWord;

        return
        [
            VerticalSplitEntry(panel, panel.AreaUnderPointer),
            HorizontalSplitEntry(panel, panel.AreaUnderPointer),
            null,
            new MenuAction(JoinFirstId, JoinLabelOf(growFirst), "Join" + growFirst, () => tree.JoinArea(split, AreaSide.First)) { ReplacesData = true },
            new MenuAction(JoinSecondId, JoinLabelOf(growSecond), "Join" + growSecond, () => tree.JoinArea(split, AreaSide.Second)) { ReplacesData = true },
            new MenuAction(SwapId, UiText.Of("Swap Areas"), "Swap", () => tree.SwapAreas(split)),
        ];
    }

    // The word of a direction is English, because the key of the icon has it too.
    private static string JoinLabelOf(string word) => word switch
    {
        "Right" => UiText.Of("Join Right"),
        "Left" => UiText.Of("Join Left"),
        "Up" => UiText.Of("Join Up"),
        "Down" => UiText.Of("Join Down"),
        _ => throw new ArgumentOutOfRangeException(nameof(word), word, null),
    };

    internal static ContextMenu Build(Control owner, List<MenuAction?> entries)
    {
        var menu = new ContextMenuTitled(owner, "area", () => Title, SplitVerticalId);
        foreach (var entry in entries)
        {
            if (entry is null)
                menu.Line();
            else
                menu.Add(entry);
        }

        return menu.Build();
    }

    // A Vertical Split makes a vertical edge. The entry starts the split mode, and a left press places the split.
    private static MenuAction VerticalSplitEntry(PanelAreas panel, AreaLeaf? area) =>
        new(SplitVerticalId, UiText.Of("Vertical Split"), "SplitVertical", () => panel.StartSplit(area!, SplitDirection.Horizontal)) { CanRun = area is not null };

    private static MenuAction HorizontalSplitEntry(PanelAreas panel, AreaLeaf? area) =>
        new(SplitHorizontalId, UiText.Of("Horizontal Split"), "SplitHorizontal", () => panel.StartSplit(area!, SplitDirection.Vertical)) { CanRun = area is not null };
}
