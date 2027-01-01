using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// An item that is moved to another list stays selected, in the tree and in the lists.
public class ProjectTreeSelectionAfterDropTests
{
    // A holds two layers, the first with two entities. B holds one layer.
    private static Scene CreateScene() => TreeFixtures.CreateScene(fill: scene =>
    {
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
    });

    [Fact]
    public void Drop_AnEntityOnAnotherLayer_SelectsItInTheTreeAndTheNewList()
    {
        var scene = CreateScene();
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[1];
        var node = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[1];
        scene.Tree.Selection.SelectedNode = node;

        scene.Tree.Drops.Drop(node, scene.LayerNodeOfA(1), DropPosition.Inside);

        var selected = scene.Tree.Selection.SelectedNode;
        Assert.NotNull(selected);
        Assert.Same(entity, selected!.Item);
        Assert.Same(Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(1))[0], selected);
        Assert.Same(entity, scene.LayerOfA(1).ModelEntityManager.SelectedItem);
        Assert.Same(scene.LayerOfA(1), scene.A.LayerManager.SelectedItem);
    }

    [Fact]
    public void Drop_AnItem_OpensTheEntriesThatHoldIt()
    {
        var scene = CreateScene();
        var node = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var target = scene.LayerNodeOfA(1);
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        target.IsExpanded = false;
        scene.Tree.CompositionNodes()[0].IsExpanded = false;

        scene.Tree.Drops.Drop(node, target, DropPosition.Inside);

        Assert.True(target.IsExpanded);
        Assert.True(scene.Tree.CompositionNodes()[0].IsExpanded);
        Assert.True(Scene.Rows<EntitiesGroup>(target)[0].IsExpanded);
    }

    [Fact]
    public void Drop_AnEntityThatIsNotSelected_SelectsIt()
    {
        var scene = CreateScene();
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var node = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        scene.Tree.Drops.Drop(node, scene.LayerNodeOfA(1), DropPosition.Inside);

        Assert.Same(entity, scene.Tree.Selection.SelectedNode!.Item);
    }

    [Fact]
    public void Drop_ALayerOnAnotherComposition_SelectsIt()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(1);
        var node = scene.LayerNodeOfA(1);
        scene.Tree.Selection.SelectedNode = node;

        scene.Tree.Drops.Drop(node, scene.Tree.CompositionNodes()[1], DropPosition.Inside);

        Assert.Same(layer, scene.Tree.Selection.SelectedNode!.Item);
        Assert.Same(scene.Tree.CompositionNodes()[1], scene.Tree.Selection.SelectedNode.Parent);
        Assert.Same(layer, scene.B.LayerManager.SelectedItem);
    }

    [Fact]
    public void Drop_AnItem_MovesAndSelectsInOneUndoStep()
    {
        var scene = CreateScene();
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[1];
        var node = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[1];
        scene.Undo.Clear();

        scene.Tree.Drops.Drop(node, scene.LayerNodeOfA(1), DropPosition.Inside);
        scene.Undo.Undo();

        Assert.Contains(entity, scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Empty(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_InTheSameList_KeepsTheSelection()
    {
        var scene = CreateScene();
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var entities = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0));
        scene.Tree.Selection.SelectedNode = entities[0];

        scene.Tree.Drops.Drop(entities[0], entities[1], DropPosition.After);

        Assert.Same(entity, scene.Tree.Selection.SelectedNode!.Item);
    }

    [Fact]
    public void Drop_AnEntityThatTwoLayersShare_SelectsTheNodeInTheTargetLayer()
    {
        var scene = CreateScene();
        scene.A.LayerManager.Edits.AddItem(typeof(Layer));
        var entity = (Core.Prefabs.IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(2).ModelEntityManager.Edits.AddExistingItem(entity);
        var node = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(2))[0];

        scene.Tree.Drops.Drop(node, scene.LayerNodeOfA(1), DropPosition.Inside);

        var selected = scene.Tree.Selection.SelectedNode;
        Assert.Same(entity, selected!.Item);
        Assert.Same(scene.LayerNodeOfA(1), selected.Parent);
    }

    [AvaloniaFact]
    public void Drop_ABlockedMove_KeepsTheSelection()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(0);
        var layer = scene.LayerOfA(0);
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((Core.Prefabs.IPrefab)layer.ModelEntityManager.ManagerData.Items[0]);
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(1);

        scene.Tree.Drops.Drop(node, scene.Tree.CompositionNodes()[1], DropPosition.Inside);

        Assert.Same(scene.LayerOfA(1), scene.Tree.Selection.SelectedNode!.Item);
    }
}
