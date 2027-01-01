// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drag;

// The start of a drag, the nodes of a block, the note of a drag and the steps of the keyboard grab.
public class TreeDragTests
{
    private readonly Scene scene = CreateScene([2], AddEntities);

    private static void AddEntities(Scene scene)
    {
        for (var index = 0; index < 3; index++)
            scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
    }

    private TreeNode EntityAt(int index) => scene.Rows<EntitiesGroup>(0)[index];

    private static readonly TreePress Press = new(new TreePoint(120, 0), 16, 3);

    private TreeDrag DragOf(TreeNode node) =>
        TreeDrag.Start(scene.Tree, TreeSnapshot.Of(scene.Tree.Roots), node, Press, new TreePick(TreeDragNumbers.Default), TreeSizes.Default);

    // Layer 1 of A has three entities. Every card is open.
    public TreeDragTests() => TestServiceProviderFactory.ExpandAll(scene.Tree);

    [Fact]
    public void Start_APressOnAnEntryOfASet_TakesTheSetAndMakesTheCandidates()
    {
        scene.Tree.Selection.SelectByClick(EntityAt(0));
        scene.Tree.Selection.AddToSelection(EntityAt(2));

        var drag = DragOf(EntityAt(2));

        Assert.Equal([EntityAt(0), EntityAt(2)], drag.Nodes.Nodes);
        Assert.Same(EntityAt(2), drag.Pressed);
        Assert.Same(Press, drag.Press);
        Assert.NotEmpty(drag.Candidates);
        Assert.Null(drag.Look);
    }

    [Fact]
    public void Start_APressOnAnEntryOutOfTheSet_TakesOnlyThatEntry()
    {
        scene.Tree.Selection.SelectByClick(EntityAt(0));
        scene.Tree.Selection.AddToSelection(EntityAt(2));

        var drag = DragOf(EntityAt(1));

        Assert.Equal([EntityAt(1)], drag.Nodes.Nodes);
    }

    // The textures and the mask of the first entity hold the same texture.
    private void AddOneTextureToTwoLists()
    {
        var entity = (Entity)EntityAt(0).Item!;
        var textures = entity.Texture.DiffuseTexture.TextureManager;
        textures.Edits.AddItem(typeof(CheckerBoard));
        entity.Texture.MaskTexture.TextureManager.Edits.AddExistingItem(textures.ManagerData.Items[0]);
    }

    [Fact]
    public void Start_OneTextureInTwoListsOfOneEntity_GivesTwoRowsAndMakesTheCandidates()
    {
        AddOneTextureToTwoLists();
        var texture = Assert.Single(EntityAt(0).Rows<TexturesGroup>());
        var mask = Assert.Single(EntityAt(0).Rows<TextureInputsGroup>());
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

        var drag = TreeDrag.Start(scene.Tree, snapshot, mask, Press, new TreePick(TreeDragNumbers.Default), TreeSizes.Default);

        Assert.Same(texture.Item, mask.Item);
        Assert.NotEqual(snapshot.EntryOf(texture)!.Key, snapshot.EntryOf(mask)!.Key);
        Assert.Same(mask, drag.Pressed);
        Assert.NotEmpty(drag.Candidates);
    }

    // Layer 1 of A has three entities and layer 2 of A has one. The cards keep their open state.
    private Scene? nodesScene;

    private Scene NodesScene => nodesScene ??= CreateScene([2], s =>
    {
        AddEntities(s);
        s.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(Entity));
    });

    private TreeNode NodeEntityAt(int index) => NodesScene.Rows<EntitiesGroup>(0)[index];

    private TreeNode EntityOfLayer2 => NodesScene.Rows<EntitiesGroup>(1)[0];

    private TreeDragNodes NodesOf(TreeNode pressed, params TreeNode[] selected) =>
        TreeDragNodes.Of(TreeSnapshot.Of(NodesScene.Tree.Roots), pressed, selected);

    [Fact]
    public void DragNodesOf_SelectedEntriesOfOneKind_TakesThemInTreeOrder()
    {
        var nodes = NodesOf(NodeEntityAt(0), EntityOfLayer2, NodeEntityAt(2), NodeEntityAt(0));

        Assert.Equal([NodeEntityAt(0), NodeEntityAt(2), EntityOfLayer2], nodes.Nodes);
        Assert.Same(NodeEntityAt(0), nodes.Pressed);
    }

    [Fact]
    public void DragNodesOf_AnEntryThatIsNotSelected_TakesOnlyThatEntry()
    {
        var nodes = NodesOf(NodeEntityAt(1), NodeEntityAt(0), NodeEntityAt(2));

        Assert.Equal([NodeEntityAt(1)], nodes.Nodes);
    }

    [Fact]
    public void DragNodesOf_EntriesOfTwoKinds_TakesOnlyThePressedEntry()
    {
        var nodes = NodesOf(NodeEntityAt(0), NodeEntityAt(0), NodesScene.LayerNodeOfA(1));

        Assert.Equal([NodeEntityAt(0)], nodes.Nodes);
    }

    [Fact]
    public void DragNodesOf_AnEntryUnderAnotherSelectedEntry_LeavesItWithItsCard()
    {
        var nodes = NodesOf(NodesScene.LayerNodeOfA(0), NodesScene.LayerNodeOfA(0), NodeEntityAt(1), NodesScene.LayerNodeOfA(1));

        Assert.Equal([NodesScene.LayerNodeOfA(0), NodesScene.LayerNodeOfA(1)], nodes.Nodes);
    }

    [Fact]
    public void DragNodesOf_OneItemThatShowsTwice_TakesOnlyThePressedEntry()
    {
        NodesScene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)NodeEntityAt(0).Item!);
        var shared = NodesScene.Rows<EntitiesGroup>(1).Single(node => ReferenceEquals(node.Item, NodeEntityAt(0).Item));

        var nodes = NodesOf(NodeEntityAt(0), NodeEntityAt(0), shared);

        Assert.Equal([NodeEntityAt(0)], nodes.Nodes);
    }

    private TreeDragLook LookOf(TreeNode node)
    {
        var drag = DragOf(node);
        return drag.PickCandidate(drag.Candidates[0])!;
    }

    [AvaloniaFact]
    public void WithNearCard_ACardAndAKey_NamesTheKeyThatOpensTheCard()
    {
        var look = LookOf(EntityAt(1));
        var card = scene.LayerNodeOfA(1);

        var note = TreeDragNote.WithNearCard(look, card, "E");

        Assert.Equal(TreeDragNote.OfNearCard(look, card, "E"), note);
    }

    [AvaloniaFact]
    public void WithNearCard_NoCardOrNoKey_IsThePlainNote()
    {
        var look = LookOf(EntityAt(1));

        var noCard = TreeDragNote.WithNearCard(look, null, "E");
        var noKey = TreeDragNote.WithNearCard(look, scene.LayerNodeOfA(1), null);

        Assert.Equal(TreeDragNote.Of(look), noCard);
        Assert.Equal(TreeDragNote.Of(look), noKey);
    }

    [AvaloniaFact]
    public void OfNearCard_DefaultNamesInChinese_TranslatesTheTwoNames()
    {
        var drag = DragOf(EntityAt(1));
        var look = drag.Candidates.Select(drag.PickCandidate).First(picked => picked?.HolderNode?.Item is IPrefab)!;
        var card = scene.LayerNodeOfA(1);
        var holder = (IPrefab)look.HolderNode!.Item!;
        holder.Name.Value = TypeDisplayName.DefaultNameOf(holder.GetType());
        ((IPrefab)card.Item!).Name.Value = "Scene.001";

        LanguageScope.RunInChinese(() =>
        {
            var word = UiText.Of("Composition|Group");
            Assert.NotEqual(holder.Name.Value, word);
            Assert.Equal($"移入{word}。灰色条目不能接收它。按 E 立即展开场景.001。", TreeDragNote.OfNearCard(look, card, "E"));
        });
    }

    // A drag with the press at the left top of the entry, as the keyboard grab starts it.
    private TreeDrag GrabOf(TreeNode node) =>
        TreeDrag.Start(scene.Tree, TreeSnapshot.Of(scene.Tree.Roots), node, new TreePress(new TreePoint(0, 0), 16, 0), new TreePick(TreeDragNumbers.Default), TreeSizes.Default);

    [Fact]
    public void StartIndexOf_ADragWithNoPick_IsTheCandidateOfTheGrabbedEntry()
    {
        var drag = GrabOf(EntityAt(1));

        var index = TreeGrabSteps.StartIndexOf(drag);

        Assert.Same(EntityAt(1), drag.Candidates[index].Slot.Target);
        Assert.Equal(index, TreeGrabSteps.ShownIndexOf(drag));
    }

    [Fact]
    public void ShownIndexOf_APickedCandidate_IsTheIndexOfThatCandidate()
    {
        var drag = GrabOf(EntityAt(1));
        drag.PickCandidate(drag.Candidates[2]);

        var index = TreeGrabSteps.ShownIndexOf(drag);

        Assert.Equal(2, index);
    }

    [AvaloniaFact]
    public void IndexBelow_TheLastCandidate_StaysAtTheLast()
    {
        var drag = GrabOf(EntityAt(1));
        var last = drag.Candidates.Count - 1;
        drag.PickCandidate(drag.Candidates[last]);

        var index = TreeGrabSteps.IndexBelow(drag);

        Assert.Equal(last, index);
    }

    [AvaloniaFact]
    public void IndexAbove_TheFirstCandidate_StaysAtTheFirst()
    {
        var drag = GrabOf(EntityAt(1));
        drag.PickCandidate(drag.Candidates[0]);

        var index = TreeGrabSteps.IndexAbove(drag);

        Assert.Equal(0, index);
    }

    [Fact]
    public void IndexAboveAndBelow_AShownCandidate_AreTheNeighbours()
    {
        var drag = GrabOf(EntityAt(1));
        drag.PickCandidate(drag.Candidates[2]);

        var above = TreeGrabSteps.IndexAbove(drag);
        var below = TreeGrabSteps.IndexBelow(drag);

        Assert.Equal(1, above);
        Assert.Equal(3, below);
    }
}
