// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Entity = CMiX.Core.Entities.Entity;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The set of selected entries of the tree, read and changed through the model.
public class ProjectTreeSelectionSetTests
{
    private readonly Scene scene = CreateScene([2], AddEntities);

    public ProjectTreeSelectionSetTests()
    {
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        scene.Tree.Selection.SelectedNode = null;
    }

    private static void AddEntities(Scene scene)
    {
        for (var index = 0; index < 3; index++)
            scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
    }

    private ProjectTree Tree => scene.Tree;

    private TreeNode EntityAt(int index) => scene.Rows<EntitiesGroup>(0)[index];

    private List<int> CountsOfSelectedNodes()
    {
        var counts = new List<int>();
        Tree.Selection.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TreeSelection.SelectedNodes))
                counts.Add(Tree.Selection.SelectedNodes.Count);
        };
        return counts;
    }

    [Fact]
    public void AddToSelection_AnEntry_ShowsTheNewSetOnce()
    {
        Tree.Selection.SelectByClick(EntityAt(0));
        var counts = CountsOfSelectedNodes();

        Tree.Selection.AddToSelection(EntityAt(2));

        Assert.Equal(new[] { 2 }, counts);
        Assert.Same(EntityAt(2), Tree.Selection.SelectedNode);
    }

    [Fact]
    public void SelectByClick_AnEntryOfASet_LeavesOnlyThatEntry()
    {
        Tree.Selection.SelectByClick(EntityAt(0));
        Tree.Selection.AddToSelection(EntityAt(2));

        Tree.Selection.SelectByClick(EntityAt(1));

        Assert.Equal([EntityAt(1)], Tree.Selection.SelectedNodes);
    }

    [Fact]
    public void AddOrRemoveFromSelection_AnEntryTwice_AddsItAndTakesItOut()
    {
        Tree.Selection.SelectByClick(EntityAt(0));

        Tree.Selection.AddOrRemoveFromSelection(EntityAt(1));
        var added = Tree.Selection.SelectedNodes.ToArray();
        Tree.Selection.AddOrRemoveFromSelection(EntityAt(1));

        Assert.Equal([EntityAt(0), EntityAt(1)], added);
        Assert.Equal([EntityAt(0)], Tree.Selection.SelectedNodes);
    }

    [Fact]
    public void SelectRange_WithNoFirstRow_SelectsOnlyTheRow()
    {
        Tree.Selection.SelectRange(EntityAt(2), Tree.VisibleNodes());

        Assert.Equal([EntityAt(2)], Tree.Selection.SelectedNodes);
        Assert.Same(EntityAt(2), Tree.Selection.SelectedNode);
        Assert.Same(EntityAt(2), Tree.Selection.CursorNode);
        Assert.Equal(SelectionOrigin.Pointer, Tree.Selection.Origin);
    }

    [Fact]
    public void IsOneOfSeveralSelected_AnEntryOfASetAndTheOnlySelectedEntry_IsTrueOnlyInTheSet()
    {
        Tree.Selection.SelectByClick(EntityAt(0));
        var alone = Tree.Selection.IsOneOfSeveralSelected(EntityAt(0));

        Tree.Selection.AddToSelection(EntityAt(1));

        Assert.False(alone);
        Assert.True(Tree.Selection.IsOneOfSeveralSelected(EntityAt(0)));
        Assert.False(Tree.Selection.IsOneOfSeveralSelected(EntityAt(2)));
    }

    [Fact]
    public void SelectedNodesOf_TheItemsOfTheSelectedNode_GivesTheSelectedNodesOfTheItems()
    {
        Tree.Selection.SelectByClick(EntityAt(0));
        Tree.Selection.AddToSelection(EntityAt(1));
        Tree.Selection.AddToSelection(EntityAt(2));

        var nodes = Tree.Selection.SelectedNodesOf([EntityAt(2).Item, EntityAt(0).Item]);

        Assert.Equal([EntityAt(0), EntityAt(2)], nodes);
    }

    [Fact]
    public void SelectedNodesOf_ItemsWithoutTheSelectedNode_IsEmpty()
    {
        Tree.Selection.SelectByClick(EntityAt(0));
        Tree.Selection.AddToSelection(EntityAt(1));

        var nodes = Tree.Selection.SelectedNodesOf([EntityAt(0).Item]);

        Assert.Empty(nodes);
    }

    [Fact]
    public void VisibleNodes_ATreeWithAClosedCard_GivesTheShownNodesInTreeOrder()
    {
        scene.LayerNodeOfA(0).IsExpanded = false;
        var snapshot = TreeSnapshot.Of(Tree.Roots);

        var nodes = snapshot.VisibleNodes();

        Assert.Equal(snapshot.VisibleEntries().Select(entry => entry.Node), nodes);
        Assert.DoesNotContain(EntityAt(0), nodes);
        Assert.Contains(scene.LayerNodeOfA(1), nodes);
    }
}
