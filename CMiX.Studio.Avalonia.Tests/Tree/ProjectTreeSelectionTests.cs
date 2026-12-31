using CMiX.Core.Compositing;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The tree keeps the origin of each selection: the view brings an entry into view only for some origins.
public class ProjectTreeSelectionTests
{
    // A holds two layers. B holds one layer.
    private static ProjectTree CreateTree()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.AddItem(typeof(Composition));
        project.CompositionManager.AddItem(typeof(Composition));
        var a = (Composition)project.CompositionManager.ManagerData.Items[0];
        var b = (Composition)project.CompositionManager.ManagerData.Items[1];
        a.LayerManager.AddItem(typeof(Layer));
        a.LayerManager.AddItem(typeof(Layer));
        b.LayerManager.AddItem(typeof(Layer));
        return TreeFixtures.CreateTree(provider);
    }

    [Fact]
    public void Select_FromAPointer_SetsThePointerOrigin()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[1];
        tree.Selection.Select(tree.CompositionNodes()[0], SelectionOrigin.Program);

        tree.Selection.SelectedNode = layer;

        Assert.Same(layer, tree.Selection.SelectedNode);
        Assert.Equal(SelectionOrigin.Pointer, tree.Selection.Origin);
    }

    [Fact]
    public void Select_FromAProgram_SetsTheProgramOrigin()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[1];
        tree.Selection.SelectedNode = tree.CompositionNodes()[0];
        SelectionOrigin? originAtTheChange = null;
        tree.Selection.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TreeSelection.SelectedNode))
                originAtTheChange = tree.Selection.Origin;
        };

        tree.Selection.Select(layer, SelectionOrigin.Program);

        Assert.Same(layer, tree.Selection.SelectedNode);
        Assert.Equal(SelectionOrigin.Program, tree.Selection.Origin);
        Assert.Equal(SelectionOrigin.Program, originAtTheChange);
    }

    // The changes of the selection and of the commands, in the order in which a listener gets them.
    private static List<string> EventsOf(ProjectTree tree)
    {
        var events = new List<string>();
        void Log(IRelayCommand command, string name) => command.CanExecuteChanged += (_, _) => events.Add(name);

        tree.Selection.PropertyChanged += (_, e) => events.Add(e.PropertyName!);
        Log(tree.ItemCommands.DuplicateItemCommand, "Duplicate");
        Log(tree.ItemCommands.RenameSelectedCommand, "Rename");
        Log(tree.ViewCommands.OpenSelectedCommand, "Open");
        return events;
    }

    [Fact]
    public void Select_ARow_RaisesTheSelectionThenTheSetThenTheTargetThenTheCommands()
    {
        var tree = CreateTree();
        tree.Selection.SelectedNode = tree.CompositionNodes()[0];
        var events = EventsOf(tree);

        tree.Selection.SelectedNode = tree.CompositionNodes()[0].Children[1];

        Assert.Equal(["SelectedNode", "SelectedNodes", "TargetNode", "Duplicate", "Rename", "CursorNode", "Open"], events);
    }

    [Fact]
    public void Select_ARow_MovesTheCursorAfterTheChangeOfTheSelectedNode()
    {
        var tree = CreateTree();
        var first = tree.CompositionNodes()[0];
        var second = first.Children[1];
        tree.Selection.SelectedNode = first;
        var cursors = new Dictionary<string, object?>();
        tree.Selection.PropertyChanged += (_, e) => cursors[e.PropertyName!] = tree.Selection.CursorNode;

        tree.Selection.SelectedNode = second;

        Assert.Same(first, cursors["SelectedNode"]);
        Assert.Same(first, cursors["SelectedNodes"]);
        Assert.Same(second, cursors["TargetNode"]);
    }

    [Fact]
    public void Select_NoRowWithNoCursor_RaisesTheTargetAndRefreshesTheCommands()
    {
        var tree = CreateTree();
        tree.Selection.SelectedNode = tree.CompositionNodes()[0];
        tree.Selection.CursorNode = null;
        var events = EventsOf(tree);

        tree.Selection.SelectedNode = null;

        Assert.Equal(["SelectedNode", "SelectedNodes", "TargetNode", "Duplicate", "Rename"], events);
    }

    [Fact]
    public void SelectedItem_SetByAPeer_SelectsTheRowWithNoUndoStepAndRevealsIt()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(1);
        scene.ClearUndo();

        using (scene.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
            scene.A.LayerManager.SelectedItem = scene.LayerOfA(0);

        Assert.Same(scene.LayerNodeOfA(0), scene.Tree.Selection.SelectedNode);
        Assert.Same(scene.LayerNodeOfA(0), scene.Tree.Selection.CursorNode);
        Assert.True(scene.Tree.Selection.RevealsSelection);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void Drop_AfterAMove_SelectsWithTheProgramOrigin()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[0];
        tree.Selection.SelectedNode = layer;
        Assert.Equal(SelectionOrigin.Pointer, tree.Selection.Origin);

        tree.Drops.Drop(layer, tree.CompositionNodes()[1], DropPosition.Inside);

        Assert.Same(layer.Item, tree.Selection.SelectedNode?.Item);
        Assert.Equal(SelectionOrigin.Program, tree.Selection.Origin);
    }

    [Fact]
    public void RevealsSelection_AProgramSelection_IsTrue()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[1];

        tree.Selection.Select(layer, SelectionOrigin.Program);

        Assert.True(tree.Selection.RevealsSelection);
    }

    [Fact]
    public void RevealsSelection_APointerSelection_IsFalse()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[1];

        tree.Selection.SelectedNode = layer;

        Assert.False(tree.Selection.RevealsSelection);
    }

    [Fact]
    public void RevealsSelection_APeerSelection_IsTrue()
    {
        var tree = CreateTree();
        var layer = tree.CompositionNodes()[0].Children[1];

        tree.Selection.Select(layer, SelectionOrigin.Peer);

        Assert.True(tree.Selection.RevealsSelection);
    }
}
