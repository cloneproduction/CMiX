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

public class TreeOpenCommandsTests
{
    [AvaloniaFact]
    public void CanExecute_FocusInThePanelThenADrag_LeavesOnlyExpand()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        tree.Selection.Select(scene.NodeA, SelectionOrigin.Program);

        Assert.Equal(["Expand", "ExpandBranch", "CloseLevel", "OpenLevel", "CollapseAll", "CollapseOthers"], CommandsThatCanRun(tree.OpenCommands));

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.Equal(["Expand"], CommandsThatCanRun(tree.OpenCommands));
    }

    [AvaloniaFact]
    public void CanExecute_FocusInATextBoxInADrag_TurnsExpandOff()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true, IsTextBoxFocused = () => true });
        tree.Selection.Select(scene.NodeA, SelectionOrigin.Program);

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.Empty(CommandsThatCanRun(tree.OpenCommands));
    }

    // A command can run with no check of its condition, so each method has its own check of the drag.
    [AvaloniaFact]
    public void Execute_InADrag_KeepsEveryEntryOpenOrClosed()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.Selection.Select(scene.NodeA, SelectionOrigin.Program);
        scene.NodeA.IsExpanded = true;
        scene.NodeB.IsExpanded = false;
        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));
        var before = scene.All().Select(node => node.IsExpanded).ToList();

        tree.OpenCommands.ExpandBranch();
        tree.OpenCommands.CloseLevel();
        tree.OpenCommands.OpenLevel();
        tree.OpenCommands.CollapseAll();
        var closed = tree.OpenCommands.CloseOtherEntries();

        Assert.Empty(closed);
        Assert.Equal(before, scene.All().Select(node => node.IsExpanded));
    }

    private static IEnumerable<string> CommandsThatCanRun(TreeOpenCommands commands)
    {
        var all = new Dictionary<string, ICommand>
        {
            ["Expand"] = commands.ToggleExpandTargetCommand,
            ["ExpandBranch"] = commands.ExpandBranchCommand,
            ["CloseLevel"] = commands.CloseLevelCommand,
            ["OpenLevel"] = commands.OpenLevelCommand,
            ["CollapseAll"] = commands.CollapseAllCommand,
            ["CollapseOthers"] = commands.CollapseOthersCommand
        };
        return all.Where(entry => entry.Value.CanExecute(null)).Select(entry => entry.Key).ToList();
    }
}
