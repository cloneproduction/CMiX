// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Commands;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Commands;

public class TreeItemCommandsTests
{
    // The menu of a row runs with no focus in the tree, so its two commands do not have the condition of the keys.
    [AvaloniaFact]
    public void CanExecute_FocusInThePanelThenADrag_TurnsEveryKeyOff()
    {
        var scene = CreateScene(layers: [3]);
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        tree.Selection.Select(scene.LayerNodeOfA(1), SelectionOrigin.Program);

        Assert.Equal(["DuplicateInMenu", "GroupInMenu", "Duplicate", "Group", "Rename", "Remove", "Up", "Down", "ToTop", "ToBottom"],
            CommandsThatCanRun(tree.ItemCommands));

        tree.Drag.BeginDrag(scene.LayerNodeOfA(1));

        Assert.Equal(["DuplicateInMenu"], CommandsThatCanRun(tree.ItemCommands));
    }

    [Fact]
    public void CanExecute_FocusInATextBox_LeavesOnlyTheCommandsOfTheMenu()
    {
        var scene = CreateScene(layers: [3]);
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true, IsTextBoxFocused = () => true });
        tree.Selection.Select(scene.LayerNodeOfA(1), SelectionOrigin.Program);

        Assert.Equal(["DuplicateInMenu", "GroupInMenu"], CommandsThatCanRun(tree.ItemCommands));
    }

    private static IEnumerable<string> CommandsThatCanRun(TreeItemCommands commands)
    {
        var all = new Dictionary<string, ICommand>
        {
            ["DuplicateInMenu"] = commands.DuplicateItemCommand,
            ["GroupInMenu"] = commands.GroupItemsCommand,
            ["Duplicate"] = commands.DuplicateItemByKeyCommand,
            ["Group"] = commands.GroupItemsByKeyCommand,
            ["Rename"] = commands.RenameSelectedByKeyCommand,
            ["Remove"] = commands.RemoveItemByKeyCommand,
            ["Up"] = commands.MoveItemUpByKeyCommand,
            ["Down"] = commands.MoveItemDownByKeyCommand,
            ["ToTop"] = commands.MoveItemToTopByKeyCommand,
            ["ToBottom"] = commands.MoveItemToBottomByKeyCommand
        };
        return all.Where(entry => entry.Value.CanExecute(null)).Select(entry => entry.Key).ToList();
    }
}
