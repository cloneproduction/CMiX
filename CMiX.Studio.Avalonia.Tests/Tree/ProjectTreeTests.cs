using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The tree of compositions, layers and the items of a layer follows the lists and selects through them.
public class ProjectTreeTests
{
    // Composition A holds two layers, composition B holds one. B is the selected composition.
    private static Scene CreateScene()
    {
        var scene = TreeFixtures.CreateScene();
        scene.ClearUndo();
        return scene;
    }

    private static string NameOf(IControl item) => ((IPrefab)item).Name.Value;

    // The node of a layer of A.
    private static TreeNode LayerNode(Scene scene, int index) => scene.Tree.CompositionNodes()[0].Children[index];

    // The layers of a composition: the first rows under the composition.
    private static IEnumerable<TreeNode> LayersOf(TreeNode composition) => composition.Rows<LayersGroup>();

    [Fact]
    public void Add_AnItem_StartsExpandedAndOpensItsParent()
    {
        var scene = CreateScene();
        var composition = scene.Tree.CompositionNodes()[0];
        var before = LayersOf(composition).Count();
        composition.IsExpanded = false;

        scene.A.LayerManager.Edits.AddItem(typeof(Layer));

        Assert.True(composition.IsExpanded);
        var added = LayersOf(composition).ElementAt(before);
        Assert.NotNull(added.Item);
        Assert.True(added.IsExpanded);
        Assert.All(added.Children, group => Assert.True(group.IsExpanded));
    }

    [Fact]
    public void Inspect_ANode_MarksOnlyThatNode()
    {
        var scene = CreateScene();
        var first = LayerNode(scene, 0);
        var second = LayerNode(scene, 1);

        scene.Tree.Inspector.Inspect(first);
        scene.Tree.Inspector.Inspect(second);

        Assert.False(first.IsInspected);
        Assert.True(second.IsInspected);
        Assert.Single(scene.All(), node => node.IsInspected);

        scene.Tree.Inspector.Inspect(null);

        Assert.DoesNotContain(scene.All(), node => node.IsInspected);
    }

    [Fact]
    public void ApplySnapshot_AProjectLoads_EveryEntryStartsCollapsed()
    {
        var scene = CreateScene();
        var model = (ProjectModel)scene.Project.ToModel();

        scene.Project.ApplySnapshot(model);

        // Every entry of the loaded project is collapsed: the compositions and the layers.
        Assert.NotEmpty(scene.Tree.CompositionNodes());
        Assert.All(TreeTestScreen.All(scene.Tree.CompositionNodes()), node => Assert.False(node.IsExpanded, node.Header));

        // An item that the user adds after the load is expanded again, and so are the entries above it.
        var loaded = (Composition)scene.Project.CompositionManager.ManagerData.Items[0];
        loaded.LayerManager.Edits.AddItem(typeof(Layer));
        Assert.True(scene.Tree.CompositionNodes()[0].IsExpanded);
        Assert.True(scene.Tree.CompositionNodes()[0].Children[^1].IsExpanded);
    }

    [Fact]
    public void Build_TheTree_PutsTheCompositionsAtTheTopInListOrder()
    {
        var scene = CreateScene();

        Assert.All(scene.Tree.Roots, root => Assert.Same(scene.Project.CompositionManager, root.Owner));
        Assert.Equal([scene.A, scene.B], scene.Tree.CompositionNodes().Select(node => node.Item));
        Assert.Equal([NameOf(scene.A), NameOf(scene.B)], scene.Tree.CompositionNodes().Select(node => node.Header));
    }

    [Fact]
    public void Build_ACompositionNode_HasItsLayersUnderIt()
    {
        var scene = CreateScene();

        Assert.Equal(scene.A.LayerManager.ManagerData.Items, LayersOf(scene.Tree.CompositionNodes()[0]).Select(node => node.Item));
        Assert.Same(scene.A.LayerManager, scene.Tree.CompositionNodes()[0].Lists[0].Manager);
        Assert.Same(scene.A.LayerManager, LayerNode(scene, 0).Owner);
    }

    [Fact]
    public void Build_ALayerNode_HasTheItemsOfItsListsAsChildren()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.LightManager.Edits.AddItem(typeof(LightEntity));

        var node = LayerNode(scene, 0);

        Assert.Same(layer.ModelEntityManager.ManagerData.Items[0], Assert.Single(node.Rows<EntitiesGroup>()).Item);
        Assert.Same(layer.CameraManager.ManagerData.Items[0], Assert.Single(node.Rows<CamerasGroup>()).Item);
        Assert.Same(layer.LightManager.ManagerData.Items[0], Assert.Single(node.Rows<LightsGroup>()).Item);
    }

    [Fact]
    public void Add_AnItem_AddsANode()
    {
        var scene = CreateScene();

        scene.A.LayerManager.Edits.AddItem(typeof(Layer));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));

        Assert.Equal(3, LayersOf(scene.Tree.CompositionNodes()[0]).Count());
        Assert.Single(LayerNode(scene, 0).Rows<EntitiesGroup>());
    }

    [Fact]
    public void Remove_AnItem_RemovesItsNode()
    {
        var scene = CreateScene();

        scene.A.LayerManager.Edits.RemoveItem(scene.LayerOfA(0));

        Assert.Single(LayersOf(scene.Tree.CompositionNodes()[0]));
    }

    [Fact]
    public void Move_AnItem_MovesItsNode()
    {
        var scene = CreateScene();
        var first = scene.LayerOfA(0);

        scene.A.LayerManager.Edits.MoveItem(0, 1);

        Assert.Same(first, scene.Tree.CompositionNodes()[0].Children[1].Item);
        Assert.Equal(scene.A.LayerManager.ManagerData.Items, LayersOf(scene.Tree.CompositionNodes()[0]).Select(node => node.Item));
    }

    [Fact]
    public void Move_FromAPeer_MovesTheNode()
    {
        var scene = CreateScene();
        var first = scene.LayerOfA(0);

        scene.A.LayerManager.ManagerData.Move(0, 1);

        Assert.Same(first, scene.Tree.CompositionNodes()[0].Children[1].Item);
    }

    [Fact]
    public void Rename_AnItem_ChangesTheHeader()
    {
        var scene = CreateScene();

        scene.LayerOfA(0).Name.Value = "Back";

        Assert.Equal("Back", LayerNode(scene, 0).Header);
    }

    [Fact]
    public void Move_ALayerToAnotherComposition_MovesItsNode()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);

        scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.Single(LayersOf(scene.Tree.CompositionNodes()[0]));
        Assert.Equal(2, LayersOf(scene.Tree.CompositionNodes()[1]).Count());
        Assert.Same(moved, scene.Tree.CompositionNodes()[1].Children[0].Item);
        Assert.Same(scene.B.LayerManager, scene.Tree.CompositionNodes()[1].Children[0].Owner);
    }

    [Fact]
    public void Dispose_TheTree_StopsFollowingTheLists()
    {
        var scene = CreateScene();
        var node = scene.Tree.CompositionNodes()[0];

        scene.Tree.Dispose();
        scene.A.LayerManager.Edits.AddItem(typeof(Layer));

        Assert.Equal(2, LayersOf(node).Count());
    }

    [Fact]
    public void Select_ALayerNode_SelectsTheCompositionAndTheLayer()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);

        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0);

        Assert.Same(scene.A, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(layer, scene.A.LayerManager.SelectedItem);
    }

    [Fact]
    public void Select_AnEntityNode_SelectsTheWholeChain()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var first = layer.ModelEntityManager.ManagerData.Items[0];

        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0).Rows<EntitiesGroup>()[0];

        Assert.Same(scene.A, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(layer, scene.A.LayerManager.SelectedItem);
        Assert.Same(first, layer.ModelEntityManager.SelectedItem);
    }

    [Fact]
    public void Select_ANode_IsOneUndoStep()
    {
        var scene = CreateScene();
        var secondLayer = scene.LayerOfA(1);
        scene.Undo.Clear();

        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0);
        Assert.Same(scene.A, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(scene.LayerOfA(0), scene.A.LayerManager.SelectedItem);

        scene.Undo.Undo();

        Assert.Same(scene.B, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(secondLayer, scene.A.LayerManager.SelectedItem);
    }

    [Fact]
    public void Select_AnItemInTheLists_MovesTheSelectedNode()
    {
        var scene = CreateScene();

        scene.A.LayerManager.SelectAt(0);

        Assert.Same(scene.LayerOfA(0), scene.Tree.Selection.SelectedNode!.Item);
    }

    [Fact]
    public void Select_NoNode_KeepsTheSelectionOfTheLists()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0);
        scene.Undo.Clear();

        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0);

        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void Remove_TheSelectedNode_SelectsTheParent()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = layer.ModelEntityManager.ManagerData.Items[0];
        scene.Tree.Selection.SelectedNode = LayerNode(scene, 0).Rows<EntitiesGroup>()[0];

        layer.ModelEntityManager.Edits.RemoveItem(entity);

        Assert.Same(LayerNode(scene, 0), scene.Tree.Selection.SelectedNode);
    }

    [Fact]
    public void Remove_TheSelectedComposition_SelectsTheNeighbor()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[1];

        scene.Project.CompositionManager.Edits.RemoveItem(scene.B);

        Assert.Same(scene.A, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(scene.A, scene.Tree.Selection.SelectedNode!.Item);
    }

    [Fact]
    public void EnsureCursor_NoCursorAndASelection_PutsTheCursorOnTheSelectedNode()
    {
        var scene = CreateScene();
        var selected = LayerNode(scene, 1);
        scene.Tree.Selection.SelectedNode = selected;
        scene.Tree.Selection.CursorNode = null;

        scene.Tree.Selection.EnsureCursor();

        Assert.Same(selected, scene.Tree.Selection.CursorNode);
    }

    [Fact]
    public void EnsureCursor_NoCursorAndNoSelection_PutsTheCursorOnTheFirstRoot()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = null;

        scene.Tree.Selection.EnsureCursor();

        Assert.Same(scene.Tree.Roots[0], scene.Tree.Selection.CursorNode);
    }

    [Fact]
    public void EnsureCursor_ACursor_KeepsTheCursor()
    {
        var scene = CreateScene();
        scene.Tree.Selection.SelectedNode = LayerNode(scene, 1);
        var cursor = LayerNode(scene, 0);
        scene.Tree.Selection.CursorNode = cursor;

        scene.Tree.Selection.EnsureCursor();

        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
    }

    [Fact]
    public void Remove_TheOnlyComposition_ClearsTheSelection()
    {
        var scene = CreateScene();
        scene.Project.CompositionManager.Edits.RemoveItem(scene.A);
        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[0];

        scene.Project.CompositionManager.Edits.RemoveItem(scene.B);

        // The Compositions entry is the top of the tree: it is not selected for the inspector, so the selection is empty.
        Assert.Null(scene.Tree.Selection.SelectedNode);
    }
}
