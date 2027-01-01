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

public class TreeHideCommandsTests
{
    [AvaloniaFact]
    public void CanExecute_FocusInThePanelThenADrag_TurnsEveryCommandOff()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        tree.Selection.Select(scene.LayerNodeOfA(0), SelectionOrigin.Program);

        Assert.Equal(["Hide", "ShowAll"], CommandsThatCanRun(tree.HideCommands));

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.Empty(CommandsThatCanRun(tree.HideCommands));
    }

    // A command can run with no check of its condition, so each method has its own check of the drag.
    [AvaloniaFact]
    public void Execute_InADrag_KeepsTheHiddenEntries()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        scene.LayerOfA(0).Hidden.Value = true;
        tree.Selection.Select(scene.LayerNodeOfA(0), SelectionOrigin.Program);
        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        tree.HideCommands.ToggleHideTarget();
        tree.HideCommands.ShowAll();

        Assert.True(scene.LayerOfA(0).Hidden.Value);
    }

    private static IEnumerable<string> CommandsThatCanRun(TreeHideCommands commands)
    {
        var all = new Dictionary<string, ICommand>
        {
            ["Hide"] = commands.ToggleHideTargetCommand,
            ["ShowAll"] = commands.ShowAllCommand
        };
        return all.Where(entry => entry.Value.CanExecute(null)).Select(entry => entry.Key).ToList();
    }
}
