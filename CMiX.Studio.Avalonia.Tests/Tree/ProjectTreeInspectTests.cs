// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The row that the inspector shows after an add, a group, a remove and an undo.
public class ProjectTreeInspectTests
{
    // Adds the type at its default place from the row, as the Add menu does.
    private static TreeNode Add(ProjectTree tree, TreeNode row, Type type)
    {
        var add = tree.GetAddGroups(row).SelectMany(group => group.Leaves).First(add => add.Type == type);
        return tree.AddItemAndSelect(add, add.Places.Default!, _ => false)!;
    }

    [Fact]
    public void AddItemAndSelect_ANewRow_ShowsItInTheInspector()
    {
        var scene = CreateScene();
        scene.Tree.SelectedNode = scene.LayerNode;
        scene.Tree.Inspect(scene.LayerNode);

        var blur = Add(scene.Tree, scene.LayerNode, typeof(Blur));

        Assert.IsType<Blur>(blur.Item);
        Assert.Same(blur, scene.Tree.InspectedNode);
    }

    [Fact]
    public void GroupItems_TwoRows_ShowsTheGroup()
    {
        var scene = CreateScene();
        scene.Tree.SelectedNode = scene.LayerNodeOfA(0);
        scene.Tree.AddToSelection(scene.LayerNodeOfA(1));
        scene.Tree.Inspect(scene.LayerNodeOfA(0));

        scene.Tree.GroupItemsCommand.Execute(null);

        var group = Assert.Single(scene.NodeA.Children);
        Assert.IsType<Composition>(group.Item);
        Assert.Same(group, scene.Tree.InspectedNode);
    }
}
