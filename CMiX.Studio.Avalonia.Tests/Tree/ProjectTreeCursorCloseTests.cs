using Avalonia.Headless.XUnit;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// An entry that closes over the cursor takes the cursor, so the cursor is never on a hidden entry.
// The selection does not change.
public class ProjectTreeCursorCloseTests
{
    // A with two layers. Each layer holds an Echo filter. Every entry is open.
    private static Scene Scene()
    {
        var scene = CreateScene([2], s => s.Layer.TextureModifierManager.Edits.AddItem(typeof(Echo)));
        scene.LayerOfA(1).TextureModifierManager.Edits.AddItem(typeof(Echo));
        foreach (var node in scene.All())
            node.IsExpanded = true;
        return scene;
    }

    private static TreeNode EchoOf(Scene scene, int layer) =>
        scene.All().Single(node => node.Item is Echo && ReferenceEquals(node.Item, scene.LayerOfA(layer).TextureModifierManager.ManagerData.Items[0]));

    private static void AssertCursorShows(Scene scene) =>
        Assert.Contains(scene.Tree.Selection.CursorNode!, scene.Tree.VisibleNodes());

    [Fact]
    public void Collapse_CursorUnder_MovesCursorToTheEntry()
    {
        var scene = Scene();
        var selected = scene.LayerNodeOfA(0);
        scene.Tree.Selection.SelectedNode = selected;
        scene.Tree.Selection.CursorNode = EchoOf(scene, 1);

        scene.LayerNodeOfA(1).IsExpanded = false;

        Assert.Same(scene.LayerNodeOfA(1), scene.Tree.Selection.CursorNode);
        Assert.Same(selected, scene.Tree.Selection.SelectedNode);
    }

    [Fact]
    public void Collapse_CursorNotUnder_KeepsTheCursor()
    {
        var scene = Scene();
        var cursor = EchoOf(scene, 0);
        scene.Tree.Selection.CursorNode = cursor;

        scene.LayerNodeOfA(1).IsExpanded = false;

        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
    }

    [Fact]
    public void Collapse_TheCursorEntry_KeepsTheCursor()
    {
        var scene = Scene();
        var cursor = scene.LayerNodeOfA(1);
        scene.Tree.Selection.CursorNode = cursor;

        cursor.IsExpanded = false;

        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
    }

    // Two parents of the cursor close, in either order. The cursor ends on the higher one, the entry that shows.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Collapse_NestedEntries_MovesCursorToTheHighestClosedEntry(bool innerFirst)
    {
        var scene = Scene();
        var echo = EchoOf(scene, 1);
        var inner = scene.LayerNodeOfA(1);
        var outer = scene.NodeA;
        Assert.NotSame(inner, outer);
        scene.Tree.Selection.CursorNode = echo;

        foreach (var entry in innerFirst ? new[] { inner, outer } : [outer, inner])
            entry.IsExpanded = false;

        Assert.Same(outer, scene.Tree.Selection.CursorNode);
        AssertCursorShows(scene);
    }

    // The end of the search opens the parents of the cursor entry, so the cursor stays on its entry.
    [AvaloniaFact]
    public void Clear_TheSearch_KeepsTheCursorOnItsEntry()
    {
        var scene = Scene();
        foreach (var node in scene.All())
            node.IsExpanded = false;
        scene.Tree.Selection.SelectedNode = null;
        scene.Tree.Search.SearchText = "Echo";
        var echo = EchoOf(scene, 1);
        scene.Tree.Selection.CursorNode = echo;

        scene.Tree.Search.SearchText = string.Empty;

        Assert.Same(echo, scene.Tree.Selection.CursorNode);
        AssertCursorShows(scene);
        Assert.Null(scene.Tree.Selection.SelectedNode);
    }

    // CollapseOthers keeps the path to the cursor open, so the cursor stays on its entry. A cursor under the selected entry does
    // not count: the cursor is the target.
    [Fact]
    public void CollapseOthers_ACursorDeepInTheTree_KeepsTheCursorOnItsEntry()
    {
        var scene = Scene();
        var selected = EchoOf(scene, 0);
        scene.Tree.Selection.SelectedNode = selected;
        var cursor = EchoOf(scene, 1);
        scene.Tree.Selection.CursorNode = cursor;

        var closed = scene.Tree.OpenCommands.CloseOtherEntries();

        Assert.NotEmpty(closed);
        Assert.Same(cursor, scene.Tree.Selection.CursorNode);
        Assert.Same(selected, scene.Tree.Selection.SelectedNode);
        AssertCursorShows(scene);
    }
}
