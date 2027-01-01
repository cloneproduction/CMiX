// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The row that the inspector shows after an add, a group, a remove and an undo.
public class ProjectTreeInspectTests
{
    // Adds the type at its default place from the row, as the Add menu does.
    private static TreeNode Add(ProjectTree tree, TreeNode row, Type type)
    {
        var add = tree.Adds.GetAddGroups(row).SelectMany(group => group.Leaves).First(add => add.Type == type);
        return tree.Adds.AddItemAndSelect(add, add.Places.Default!, _ => false)!;
    }

    [AvaloniaFact]
    public void AddItemAndSelect_ANewRow_ShowsItInTheInspector()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNode;
        scene.Tree.Inspector.Inspect(scene.LayerNode);

        var blur = Add(scene.Tree, scene.LayerNode, typeof(Blur));

        Assert.IsType<Blur>(blur.Item);
        Assert.Same(blur, scene.Tree.Inspector.InspectedNode);
    }

    [Fact]
    public void GroupItems_TwoRows_ShowsTheGroup()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);
        scene.Tree.Selection.AddToSelection(scene.LayerNodeOfA(1));
        scene.Tree.Inspector.Inspect(scene.LayerNodeOfA(0));

        scene.Tree.ItemCommands.GroupItemsCommand.Execute(null);

        var group = Assert.Single(scene.NodeA.Children);
        Assert.IsType<Composition>(group.Item);
        Assert.Same(group, scene.Tree.Inspector.InspectedNode);
    }

    [Fact]
    public void NodeRemoved_TheShownRow_ShowsTheNeighbor()
    {
        var scene = CreateScene([3]);
        var row = scene.LayerNodeOfA(1);
        var neighbor = scene.LayerNodeOfA(0);
        scene.Tree.Selection.SelectedNode = row;
        scene.Tree.Inspector.Inspect(row);

        scene.Tree.ItemCommands.RemoveItemByKeyCommand.Execute(null);

        Assert.Same(neighbor, scene.Tree.Selection.SelectedNode);
        Assert.Same(neighbor, scene.Tree.Inspector.InspectedNode);
    }

    [Fact]
    public void NodeRemoved_TheLastRowOfAList_ShowsTheParent()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = Assert.Single(scene.Rows<EntitiesGroup>(0));
        scene.Tree.Selection.SelectedNode = entity;
        scene.Tree.Inspector.Inspect(entity);

        scene.Tree.ItemCommands.RemoveItemByKeyCommand.Execute(null);

        Assert.Same(scene.LayerNode, scene.Tree.Selection.SelectedNode);
        Assert.Same(scene.LayerNode, scene.Tree.Inspector.InspectedNode);
    }

    [AvaloniaFact]
    public void Undo_AnAddTwoTimes_ShowsTheRowBeforeEachTime()
    {
        var scene = CreateScene();
        var row = scene.LayerNodeOfA(1);

        for (var time = 0; time < 2; time++)
        {
            scene.Tree.Selection.SelectedNode = row;
            scene.Tree.Inspector.Inspect(row);
            var added = Add(scene.Tree, row, typeof(Layer));
            Assert.Same(added, scene.Tree.Inspector.InspectedNode);

            scene.Undo.Undo();

            Assert.Same(row, scene.Tree.Selection.SelectedNode);
            Assert.Same(row, scene.Tree.Inspector.InspectedNode);
        }
    }

    [Fact]
    public void Undo_AGroup_ShowsTheSelectedRow()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);
        scene.Tree.Selection.AddToSelection(scene.LayerNodeOfA(1));
        scene.Tree.Inspector.Inspect(scene.LayerNodeOfA(0));
        scene.Tree.ItemCommands.GroupItemsCommand.Execute(null);

        scene.Undo.Undo();

        Assert.Equal(2, scene.NodeA.Children.Count);
        Assert.IsType<Layer>(scene.Tree.Selection.SelectedNode!.Item);
        Assert.Same(scene.Tree.Selection.SelectedNode, scene.Tree.Inspector.InspectedNode);
    }

    [AvaloniaFact]
    public void Undo_WithAnotherRowShown_KeepsTheInspector()
    {
        var scene = CreateScene();
        Add(scene.Tree, scene.LayerNodeOfA(0), typeof(Layer));
        scene.Tree.Inspector.Inspect(scene.NodeB);

        scene.Undo.Undo();
        Assert.Same(scene.NodeB, scene.Tree.Inspector.InspectedNode);

        scene.Undo.Redo();
        Assert.Same(scene.NodeB, scene.Tree.Inspector.InspectedNode);
    }

    // The remove of a redo takes the shown row away. The undo of the remove brings the row back and does not move the inspector.
    [Fact]
    public void Redo_ARemoveOfTheShownRow_ShowsTheSelectedRow()
    {
        var scene = CreateScene([3]);
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(1);
        scene.Tree.ItemCommands.RemoveItemByKeyCommand.Execute(null);
        scene.Tree.Inspector.Inspect(scene.NodeA);

        scene.Undo.Undo();
        Assert.Same(scene.NodeA, scene.Tree.Inspector.InspectedNode);

        scene.Tree.Inspector.Inspect(scene.LayerNodeOfA(1));
        scene.Undo.Redo();
        Assert.Same(scene.LayerNodeOfA(0), scene.Tree.Selection.SelectedNode);
        Assert.Same(scene.LayerNodeOfA(0), scene.Tree.Inspector.InspectedNode);
    }

    // The light takes the translate modifier and refuses the scale modifier, so the first one goes back.
    [Fact]
    public void DropBlock_ARefusedBlockWithTheShownRow_ShowsTheSelectedRowAndThenStaysThere()
    {
        var scene = CreateScene([1]);
        scene.Layer.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        scene.Layer.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        scene.Layer.LightManager.Edits.AddItem(typeof(LightEntity));
        var modifiers = scene.Rows<ModifiersGroup>(0);
        scene.Tree.Selection.SelectedNode = modifiers[0];
        scene.Tree.Inspector.Inspect(modifiers[0]);

        scene.Tree.Drops.DropBlock(modifiers, modifiers[0], scene.Rows<LightsGroup>(0)[0], DropPosition.Inside);

        Assert.Equal(2, scene.Layer.ModifierManager.ManagerData.Items.Count);
        var shown = scene.Tree.Inspector.InspectedNode;
        Assert.NotNull(shown);
        Assert.Same(scene.Tree.Selection.SelectedNode, shown);

        scene.Tree.Selection.SelectedNode = scene.NodeA;
        scene.A.Name.Value = "Changed";
        Assert.Same(shown, scene.Tree.Inspector.InspectedNode);
    }

    // A disposed tree does not answer to an undo of the project.
    [AvaloniaFact]
    public void Dispose_BeforeAnUndo_LeavesTheInspector()
    {
        var scene = CreateScene();
        var row = Add(scene.Tree, scene.LayerNodeOfA(0), typeof(Layer));

        scene.Tree.Dispose();
        scene.Undo.Undo();

        Assert.Same(row, scene.Tree.Inspector.InspectedNode);
    }
}
