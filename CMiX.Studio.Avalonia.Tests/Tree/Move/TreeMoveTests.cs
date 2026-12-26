// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move;

// The move of one entry against the real drop. TreeMoveBlockTests moves a block.
public class TreeMoveTests
{
    // Layer 1 of A has two entities with modifiers, a camera and a filter. Layer 2 of A has only a filter.
    // B has an empty layer that is closed and a layer with one entity. Every empty list is closed.
    internal static Scene CreateScene()
    {
        var scene = Opened(TreeFixtures.CreateScene([2, 2], Fill));
        scene.LayerNodeOfB(0).IsExpanded = false;
        return scene;
    }

    // The second entity of layer 1 of A shows under layer 2 of A too.
    internal static Scene CreateSharedScene()
    {
        var scene = Opened(TreeFixtures.CreateScene([2, 2], ShareAnEntity));
        scene.LayerNodeOfA(1).IsExpanded = false;
        return scene;
    }

    // The entity of B, which has no modifiers, shows under both layers of B.
    private static Scene CreateSharedCardScene() => Opened(TreeFixtures.CreateScene([2, 2], ShareTheEntityOfB));

    private static void ShareTheEntityOfB(Scene scene)
    {
        Fill(scene);
        LayerOfB(scene, 0).ModelEntityManager.AddExistingItem((IPrefab)LayerOfB(scene, 1).ModelEntityManager.ManagerData.Items[0]);
    }

    private static IReadOnlyList<TreeSlot> SlotsOf(Scene scene, TreeNode source) =>
        new TreeSlots(new TreeDropRules()).Of(TreeSnapshot.Of(scene.Tree.Roots), source);

    private static TreeSnapshot MoveOf(Scene scene, TreeNode source, TreeSlot slot)
    {
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        return TreeMove.Of(snapshot, EntryOf(snapshot, source), slot);
    }

    private static TreeSlot InsideSlot(TreeNode source, TreeNode card) =>
        new(card, DropPosition.Inside, new TreeDropRules().PlaceOf(source, card, DropPosition.Inside)!.Value, TreeKeys.Of(card));

    private static TreeSlot SlotAt(Scene scene, TreeNode source, ListPlace place) =>
        SlotsOf(scene, source).Single(slot => slot.ListPlace == place);

    internal static TreeEntry EntryOf(TreeSnapshot snapshot, TreeNode node) =>
        AllEntries(snapshot.Roots).Single(entry => ReferenceEquals(entry.Node, node));

    internal static TreeEntry EntryOf(TreeSnapshot snapshot, TreeEntryKey key) =>
        AllEntries(snapshot.Roots).Single(entry => entry.Key.Equals(key));

    internal sealed record Shown(TreeEntryKey Key, int Depth);

    // The real tree opens the entries of a moved card. The view restores them after the drop.
    private static Shown[] ShownEntries(TreeSnapshot snapshot, IControl moved) =>
        snapshot.VisibleEntries().Where(entry => !IsUnder(entry.Key.Parent, moved)).Select(entry => new Shown(entry.Key, entry.Depth)).ToArray();

    internal static bool IsUnder(TreeEntryKey? key, IControl moved)
    {
        for (; key is not null; key = key.Parent)
            if (ReferenceEquals(key.Model, moved))
                return true;

        return false;
    }

    private static async Task<int> AssertEverySlotGivesTheEntriesOfTheRealDrop(Func<Scene> create, Func<Scene, TreeNode> pickSource)
    {
        var first = create();
        var count = SlotsOf(first, pickSource(first)).Count;
        for (var index = 0; index < count; index++)
        {
            var scene = create();
            var source = pickSource(scene);
            var slot = SlotsOf(scene, source)[index];
            var moved = source.Item!;

            var expected = ShownEntries(MoveOf(scene, source, slot), moved);
            scene.Tree.Drop(source, slot.Target, slot.Position);

            Assert.Equal(expected, ShownEntries(TreeSnapshot.Of(scene.Tree.Roots), moved));
        }

        return count;
    }

    public static TheoryData<string> Sources => ["composition", "layer", "layer of B", "entity", "entity of B", "modifier", "camera", "filter"];

    private static TreeNode SourceOf(Scene scene, string name) => name switch
    {
        "composition" => scene.NodeA,
        "layer" => scene.LayerNodeOfA(0),
        "layer of B" => scene.LayerNodeOfB(1),
        "entity" => Entity(scene, 0),
        "entity of B" => EntityOfB(scene),
        "modifier" => Modifier(scene, 1, 0),
        "camera" => scene.Group<CamerasGroup>(0).Children[0],
        _ => scene.Group<FiltersGroup>(1).Children[0]
    };

    [Theory]
    [MemberData(nameof(Sources))]
    public async Task Of_EverySlotOfTheSource_GivesTheEntriesOfTheRealDrop(string name)
    {
        var count = await AssertEverySlotGivesTheEntriesOfTheRealDrop(CreateScene, scene => SourceOf(scene, name));

        Assert.True(count > 1, name);
    }

    public static TheoryData<string> SharedSources => ["modifier of the shared entity", "modifier", "entity"];

    private static TreeNode SharedSourceOf(Scene scene, string name) => name switch
    {
        "modifier of the shared entity" => Modifier(scene, 1, 0),
        "modifier" => Modifier(scene, 0, 1),
        _ => Entity(scene, 0)
    };

    [Theory]
    [MemberData(nameof(SharedSources))]
    public async Task Of_EverySlotOfATreeWithASharedEntity_GivesTheEntriesOfTheRealDrop(string name)
    {
        var count = await AssertEverySlotGivesTheEntriesOfTheRealDrop(CreateSharedScene, scene => SharedSourceOf(scene, name));

        Assert.True(count > 1, name);
    }

    private static readonly string[] AllSources =
        ["composition", "layer", "layer of B", "entity", "entity of B", "modifier", "first modifier", "second modifier", "camera", "filter"];

    public static TheoryData<string, string> ScenesAndSources
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var scene in new[] { "plain", "closed", "shared entity", "shared card" })
                foreach (var source in AllSources)
                    data.Add(scene, source);

            return data;
        }
    }

    // The entity with two modifiers, layer 2 of A and composition B are closed.
    internal static Scene CreateClosedScene()
    {
        var scene = CreateScene();
        Entity(scene, 0).IsExpanded = false;
        scene.LayerNodeOfA(1).IsExpanded = false;
        scene.NodeB.IsExpanded = false;
        return scene;
    }

    internal static Scene SceneOf(string name) => name switch
    {
        "closed" => CreateClosedScene(),
        "shared entity" => CreateSharedScene(),
        "shared card" => CreateSharedCardScene(),
        _ => CreateScene()
    };

    private static TreeNode AnySourceOf(Scene scene, string name) => name switch
    {
        "first modifier" => Modifier(scene, 0, 0),
        "second modifier" => Modifier(scene, 0, 1),
        _ => SourceOf(scene, name)
    };

    private static TreePlace? PlaceByMoveOf(TreeSnapshot snapshot, TreeEntry source, TreeSlot slot)
    {
        var moved = TreeMove.Of(snapshot, source, slot);
        return moved.EntryOf(source.Node!) is { } entry ? TreeLayout.Of(moved, TreeSizes.Default).PlaceOf(entry.Key) : null;
    }

    [Theory]
    [MemberData(nameof(ScenesAndSources))]
    public void PlaceOf_EverySlotOfTheSource_EqualsThePlaceInTheLayoutOfTheMove(string sceneName, string sourceName)
    {
        var scene = SceneOf(sceneName);
        var source = AnySourceOf(scene, sourceName);
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var entry = EntryOf(snapshot, source);
        var slots = SlotsOf(scene, source);

        var places = slots.Select(TreeCountedTree.Of(snapshot, entry, TreeSizes.Default).PlaceOf).ToArray();

        Assert.NotEmpty(slots);
        Assert.Equal(slots.Select(slot => PlaceByMoveOf(snapshot, entry, slot)), places);
    }

    [Fact]
    public void Of_AMoveInsideOneComposition_KeepsTheEntriesOfTheOtherCompositionAsTheSameObjects()
    {
        var scene = CreateScene();
        var source = Entity(scene, 0);
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

        var moved = TreeMove.Of(snapshot, EntryOf(snapshot, source), InsideSlot(source, scene.LayerNodeOfA(1)));

        Assert.Same(EntryOf(snapshot, scene.NodeB), EntryOf(moved, TreeKeys.Of(scene.NodeB)));
        Assert.NotSame(EntryOf(snapshot, scene.NodeA), EntryOf(moved, TreeKeys.Of(scene.NodeA)));
    }

    [Fact]
    public void Of_ADropIntoAClosedCard_OpensEveryEntryOnThePath()
    {
        var scene = CreateScene();
        var card = scene.LayerNodeOfB(0);

        var moved = MoveOf(scene, Entity(scene, 0), InsideSlot(Entity(scene, 0), card));

        var entities = EntryOf(moved, new TreeEntryKey(LayerOfB(scene, 0).ModelEntityManager, TreeKeys.Of(card)));
        Assert.True(entities.IsExpanded);
        Assert.True(EntryOf(moved, TreeKeys.Of(card)).IsExpanded);
        Assert.Contains(moved.VisibleEntries(), entry => ReferenceEquals(entry.Node, Entity(scene, 0)));
    }

    [Fact]
    public void Of_ADropIntoAHiddenList_MakesTheGroupEntryAppearWithTheSourceAsItsOnlyEntry()
    {
        var scene = CreateScene();
        scene.LayerOfA(1).ModifierManager.AddItem(typeof(AlphaModifier));
        var layerModifiers = Scene.Group<ModifiersGroup>(scene.LayerNodeOfA(1));
        layerModifiers.IsExpanded = true;
        var source = layerModifiers.Children[0];

        var moved = MoveOf(scene, source, SlotAt(scene, source, new ListPlace(scene.A.ModifierManager, 0)));

        var composition = EntryOf(moved, scene.NodeA);
        Assert.Equal(["Layers", "Modifiers"], composition.Children.Select(entry => entry.Node!.Header));
        var modifiers = composition.Children[1];
        Assert.Same(Scene.Group<ModifiersGroup>(scene.NodeA), modifiers.Node);
        Assert.Equal(2, modifiers.Depth);
        Assert.Same(source, Assert.Single(modifiers.Children).Node);
        Assert.Equal(3, modifiers.Children[0].Depth);
    }

    [Fact]
    public void Of_AnInsideDrop_AppendsAtTheEndOfTheList()
    {
        var scene = CreateScene();
        var source = EntityOfB(scene);

        var moved = MoveOf(scene, source, InsideSlot(source, scene.LayerNodeOfA(0)));

        var entities = EntryOf(moved, scene.Group<EntitiesGroup>(0));
        Assert.Equal(3, entities.Children.Count);
        Assert.Same(source, entities.Children[^1].Node);
    }

    [Fact]
    public void Of_TheLastEntryOfAListMovesOut_LeavesTheListOut()
    {
        var scene = CreateScene();
        var source = EntityOfB(scene);

        var moved = MoveOf(scene, source, InsideSlot(source, scene.LayerNodeOfA(0)));

        Assert.Empty(EntryOf(moved, scene.LayerNodeOfB(1)).Children);
        Assert.DoesNotContain(AllEntries(moved.Roots), entry => ReferenceEquals(entry.Node, Scene.Group<EntitiesGroup>(scene.LayerNodeOfB(1))));
    }

    [Fact]
    public void Of_ACardThatMoves_KeepsItsNodeAndItsEntriesAtTheirNewDepthAndShowsClosed()
    {
        var scene = CreateScene();
        var source = scene.LayerNodeOfA(0);
        var before = EntryOf(TreeSnapshot.Of(scene.Tree.Roots), source);
        var slot = SlotAt(scene, source, new ListPlace(scene.B.LayerManager, 2));

        var moved = EntryOf(MoveOf(scene, source, slot), source);

        Assert.False(moved.IsExpanded);
        Assert.Equal(new TreeEntryKey(source.Item!, TreeKeys.Of(Scene.LayersOf(scene.NodeB))), moved.Key);
        Assert.Equal(AllEntries(before.Children).Select(entry => entry.Node), AllEntries(moved.Children).Select(entry => entry.Node));
        Assert.Equal(AllEntries(before.Children).Select(entry => entry.IsExpanded), AllEntries(moved.Children).Select(entry => entry.IsExpanded));
        Assert.All(moved.Children, entry => Assert.Equal(4, entry.Depth));
    }

    [Fact]
    public void Of_ADropIntoTheHiddenListOfASharedCard_ShowsTheListUnderBothCardsAsTheRealDrop()
    {
        var scene = CreateSharedCardScene();
        var source = Modifier(scene, 0, 0);
        var modifiers = ((Entity)LayerOfB(scene, 1).ModelEntityManager.ManagerData.Items[0]).ModifierManager;
        var slot = SlotAt(scene, source, new ListPlace(modifiers, 0));
        var item = source.Item!;

        var moved = MoveOf(scene, source, slot);
        scene.Tree.Drop(source, slot.Target, slot.Position);

        var lists = AllEntries(moved.Roots).Where(entry => ReferenceEquals(entry.Key.Model, modifiers)).ToArray();
        Assert.Equal(2, lists.Length);
        Assert.All(lists, list => Assert.Same(item, Assert.Single(list.Children).Key.Model));
        Assert.Equal(ShownEntries(TreeSnapshot.Of(scene.Tree.Roots), item), ShownEntries(moved, item));
    }

    [Fact]
    public void Of_ADropIntoAListThatShowsTwice_AddsTheEntryUnderBothCards()
    {
        var scene = CreateSharedScene();
        var source = Modifier(scene, 0, 0);
        var shared = Entity(scene, 1);

        var moved = MoveOf(scene, source, SlotAt(scene, source, new ListPlace(((Entity)shared.Item!).ModifierManager, 1)));

        var entries = AllEntries(moved.Roots).Where(entry => ReferenceEquals(entry.Key.Model, source.Item)).ToArray();
        Assert.Equal(2, entries.Length);
        Assert.Same(source, entries[0].Node);
        Assert.Null(entries[1].Node);
        Assert.Same(scene.LayerOfA(1).ModelEntityManager, entries[1].Key.Parent!.Parent!.Parent!.Model);
        Assert.True(EntryOf(moved, scene.LayerNodeOfA(1)).IsExpanded);
    }

    // One open entry that shows the entities, then the cameras, of the first layer. The source is the first camera.
    private sealed class TwoListCase : IDisposable
    {
        public TwoListCase()
        {
            var scene = TreeFixtures.CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
            Entry = EntryOfEntitiesAndCameras(scene);
            Entry.IsExpanded = true;
        }

        public TreeNode Entry { get; }

        public TreeNode Source => Entry.Children[2];

        public TreeSnapshot Snapshot() => TreeSnapshot.Of([Entry]);

        public IReadOnlyList<TreeSlot> Slots() => new TreeSlots(new TreeDropRules()).Of(Snapshot(), Source);

        public void Dispose() => Entry.Dispose();
    }

    [Fact]
    public void Of_EverySlotOfARowInTheSecondListOfItsParent_GivesTheEntriesOfTheRealDrop()
    {
        int count;
        using (var first = new TwoListCase())
            count = first.Slots().Count;

        for (var index = 0; index < count; index++)
        {
            using var move = new TwoListCase();
            var slot = move.Slots()[index];
            var snapshot = move.Snapshot();
            var moved = move.Source.Item!;

            var expected = ShownEntries(TreeMove.Of(snapshot, EntryOf(snapshot, move.Source), slot), moved);
            new TreeDropRules().Drop(move.Source, slot.Target, slot.Position);

            Assert.Equal(expected, ShownEntries(move.Snapshot(), moved));
        }

        Assert.True(count > 1);
    }

    [Fact]
    public void PlaceOf_EverySlotOfARowInTheSecondListOfItsParent_EqualsThePlaceInTheLayoutOfTheMove()
    {
        using var move = new TwoListCase();
        var snapshot = move.Snapshot();
        var entry = EntryOf(snapshot, move.Source);
        var slots = move.Slots();

        var places = slots.Select(TreeCountedTree.Of(snapshot, entry, TreeSizes.Default).PlaceOf).ToArray();

        Assert.True(slots.Count > 1);
        Assert.Equal(slots.Select(slot => PlaceByMoveOf(snapshot, entry, slot)), places);
    }
}
