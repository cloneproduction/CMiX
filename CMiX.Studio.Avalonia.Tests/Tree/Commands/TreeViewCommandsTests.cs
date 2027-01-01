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

public class TreeViewCommandsTests
{
    [AvaloniaFact]
    public void CanExecute_FocusInThePanelThenADrag_TurnsEveryCommandOff()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        tree.Selection.Select(scene.LayerNodeOfA(0), SelectionOrigin.Program);

        Assert.Equal(["Add", "Menu", "Grab", "Reveal", "Inspect", "Open"], CommandsThatCanRun(tree.ViewCommands));

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.Empty(CommandsThatCanRun(tree.ViewCommands));
    }

    // Enter has the focus of the entries itself (TreeKeyInput), so OpenSelected has no condition of the keys.
    [Fact]
    public void CanExecute_FocusInATextBox_LeavesOnlyOpenSelected()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true, IsTextBoxFocused = () => true });
        tree.Selection.Select(scene.LayerNodeOfA(0), SelectionOrigin.Program);

        Assert.Equal(["Open"], CommandsThatCanRun(tree.ViewCommands));
    }

    private static IEnumerable<string> CommandsThatCanRun(TreeViewCommands commands)
    {
        var all = new Dictionary<string, ICommand>
        {
            ["Add"] = commands.AddAtTargetCommand,
            ["Menu"] = commands.OpenMenuAtTargetCommand,
            ["Grab"] = commands.GrabTargetCommand,
            ["Reveal"] = commands.RevealSelectedCommand,
            ["Inspect"] = commands.InspectCursorCommand,
            ["Open"] = commands.OpenSelectedCommand
        };
        return all.Where(entry => entry.Value.CanExecute(null)).Select(entry => entry.Key).ToList();
    }
}
