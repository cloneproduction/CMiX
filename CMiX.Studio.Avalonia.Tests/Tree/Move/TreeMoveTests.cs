// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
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
    // B has an empty layer that is closed and a layer with one entity.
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
        LayerOfB(scene, 0).ModelEntityManager.Edits.AddExistingItem((IPrefab)LayerOfB(scene, 1).ModelEntityManager.ManagerData.Items[0]);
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

    // The models of the entries of the tree, read before a drop.
    internal static IReadOnlySet<object> ModelsOf(TreeSnapshot snapshot) =>
        snapshot.AllEntries().Select(entry => entry.Key.Model).ToHashSet(ReferenceEqualityComparer.Instance);

    // The entries that show outside the moved items. A row that the drop makes compares by its depth and its kind:
    // the type of its item is the model of its key, because the move cannot know the item that the drop makes.
    internal static Shown[] ShownEntries(TreeSnapshot snapshot, IReadOnlySet<object> known, IReadOnlyList<IControl> moved)
    {
        var shown = new List<Shown>();
        CollectShown(snapshot.Roots, null, known, moved, shown);
        return shown.ToArray();
    }

    private static void CollectShown(IEnumerable<TreeEntry> entries, TreeEntryKey? parent, IReadOnlySet<object> known, IReadOnlyList<IControl> moved, List<Shown> shown)
    {
        foreach (var entry in entries)
        {
            var key = new TreeEntryKey(ModelIn(entry, known), null, parent);
            if (!moved.Any(item => IsUnder(parent, item)))
                shown.Add(new Shown(key, entry.Depth));

            if (entry.IsExpanded)
                CollectShown(entry.Children, key, known, moved, shown);
        }
    }

    private static object ModelIn(TreeEntry entry, IReadOnlySet<object> known)
    {
        if (entry.NewItemType is { } made)
            return made;

        return known.Contains(entry.Key.Model) ? entry.Key.Model : entry.Key.Model.GetType();
    }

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

            var known = ModelsOf(TreeSnapshot.Of(scene.Tree.Roots));

            var expected = ShownEntries(MoveOf(scene, source, slot), known, [moved]);
            scene.Tree.Drops.Drop(source, slot.Target, slot.Position);

            Assert.Equal(expected, ShownEntries(TreeSnapshot.Of(scene.Tree.Roots), known, [moved]));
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
        "camera" => scene.Rows<CamerasGroup>(0)[0],
        _ => scene.Rows<FiltersGroup>(1)[0]
    };

    [Theory]
    [MemberData(nameof(Sources))]
    public async Task Of_EverySlotOfTheSource_GivesTheEntriesOfTheRealDrop(string name)
    {
        var count = await AssertEverySlotGivesTheEntriesOfTheRealDrop(CreateScene, scene => SourceOf(scene, name));

        Assert.True(count > 1, name);
    }

    // The scene of CreateScene, and the stack of A also holds a texture with one own filter and a texture with no filter.
    private static Scene CreateTextureScene() => Opened(TreeFixtures.CreateScene([2, 2], FillWithTextures));

    private static void FillWithTextures(Scene scene)
    {
        Fill(scene);
        scene.A.LayerManager.Edits.AddItem(typeof(CheckerBoard));
        ((CheckerBoard)scene.A.LayerManager.ManagerData.Items[^1]).TextureModifierManager.Edits.AddItem(typeof(Blur));
        scene.A.LayerManager.Edits.AddItem(typeof(CheckerBoard));
    }

    private static TreeNode TextureSourceOf(Scene scene, string name) => name switch
    {
        "texture with a filter" => scene.NodeA.Children[2],
        "texture with no filter" => scene.NodeA.Children[3],
        "filter of the texture" => scene.NodeA.Children[2].Children[0],
        _ => scene.Rows<FiltersGroup>(1)[0]
    };

    public static TheoryData<string> TextureSources => ["texture with a filter", "texture with no filter", "filter of the texture", "filter of a layer"];

    // A filter that leaves a texture or comes into it changes no other row of the texture.
    [Theory]
    [MemberData(nameof(TextureSources))]
    public async Task Of_EverySlotOfATreeWithTextures_GivesTheEntriesOfTheRealDrop(string name)
    {
        var count = await AssertEverySlotGivesTheEntriesOfTheRealDrop(CreateTextureScene, scene => TextureSourceOf(scene, name));

        Assert.True(count > 1, name);
    }

    [Theory]
    [MemberData(nameof(TextureSources))]
    public void PlaceOf_EverySlotOfATreeWithTextures_EqualsThePlaceInTheLayoutOfTheMove(string name)
    {
        var scene = CreateTextureScene();
        var source = TextureSourceOf(scene, name);
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var entry = EntryOf(snapshot, source);
        var slots = SlotsOf(scene, source);

        var places = slots.Select(TreeCountedTree.Of(snapshot, entry, TreeSizes.Default).PlaceOf).ToArray();

        Assert.NotEmpty(slots);
        Assert.Equal(slots.Select(slot => PlaceByMoveOf(snapshot, entry, slot)), places);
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
        return TreeMovePlaceEntry.Of(moved, TreeMovePlan.Of(source, slot)) is { } entry ? TreeLayout.Of(moved, TreeSizes.Default).PlaceOf(entry.Key) : null;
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

        Assert.True(EntryOf(moved, TreeKeys.Of(card)).IsExpanded);
        Assert.Contains(moved.VisibleEntries(), entry => ReferenceEquals(entry.Node, Entity(scene, 0)) && TreeKeys.Of(card).Equals(entry.Key.Parent));
    }

    [Fact]
    public void Of_AnInsideDrop_AppendsAtTheEndOfTheList()
    {
        var scene = CreateScene();
        var source = EntityOfB(scene);

        var moved = MoveOf(scene, source, InsideSlot(source, scene.LayerNodeOfA(0)));

        var entities = EntryOf(moved, scene.LayerNodeOfA(0)).Children.Where(entry => entry.Key.Model is Entity).ToArray();
        Assert.Equal(3, entities.Length);
        Assert.Same(source, entities[^1].Node);
    }

    // Layer 1 of A has a filter and entities, and the layer is closed. Layer 2 of A has only a filter.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Of_AnEntityDroppedInsideALayerWithAFilter_GivesTheEntriesAndThePlaceOfTheRealDrop(int layerIndex)
    {
        var scene = CreateScene();
        var card = scene.LayerNodeOfA(layerIndex);
        card.IsExpanded = false;
        var source = EntityOfB(scene);
        var item = source.Item!;
        var slot = InsideSlot(source, card);
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var entry = EntryOf(snapshot, source);

        var place = TreeCountedTree.Of(snapshot, entry, TreeSizes.Default).PlaceOf(slot);
        var expected = ShownEntries(MoveOf(scene, source, slot), item);
        scene.Tree.Drops.Drop(source, slot.Target, slot.Position);

        Assert.NotNull(place);
        Assert.Equal(PlaceByMoveOf(snapshot, entry, slot), place);
        Assert.Contains(item, scene.LayerOfA(layerIndex).ModelEntityManager.ManagerData.Items);
        Assert.Contains(card.Children, child => ReferenceEquals(child.Item, item));
        Assert.True(card.IsExpanded);
        Assert.Equal(expected, ShownEntries(TreeSnapshot.Of(scene.Tree.Roots), item));
    }

    [Fact]
    public void Of_TheLastEntryOfAListMovesOut_LeavesTheOwnerEmpty()
    {
        var scene = CreateScene();
        var source = EntityOfB(scene);

        var moved = MoveOf(scene, source, InsideSlot(source, scene.LayerNodeOfA(0)));

        Assert.Empty(EntryOf(moved, scene.LayerNodeOfB(1)).Children);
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
        Assert.Equal(new TreeEntryKey(source.Item!, scene.B.LayerManager, TreeKeys.Of(scene.NodeB)), moved.Key);
        Assert.Equal(AllEntries(before.Children).Select(entry => entry.Node), AllEntries(moved.Children).Select(entry => entry.Node));
        Assert.Equal(AllEntries(before.Children).Select(entry => entry.IsExpanded), AllEntries(moved.Children).Select(entry => entry.IsExpanded));
        Assert.All(moved.Children, entry => Assert.Equal(2, entry.Depth));
    }

    [Fact]
    public void Of_ADropIntoTheEmptyListOfASharedCard_ShowsTheEntryUnderBothCardsAsTheRealDrop()
    {
        var scene = CreateSharedCardScene();
        var source = Modifier(scene, 0, 0);
        var modifiers = ((Entity)LayerOfB(scene, 1).ModelEntityManager.ManagerData.Items[0]).ModifierManager;
        var slot = SlotAt(scene, source, new ListPlace(modifiers, 0) { Action = DropAction.Copy });
        var item = source.Item!;
        var known = ModelsOf(TreeSnapshot.Of(scene.Tree.Roots));

        var moved = MoveOf(scene, source, slot);
        scene.Tree.Drops.Drop(source, slot.Target, slot.Position);

        // The modifier stays, and each card of the shared entity shows a copy.
        var entries = AllEntries(moved.Roots).Where(entry => ReferenceEquals(entry.Key.Model, item)).ToArray();
        Assert.Equal(3, entries.Length);
        Assert.Equal(ShownEntries(TreeSnapshot.Of(scene.Tree.Roots), known, [item]), ShownEntries(moved, known, [item]));
    }

    [Fact]
    public void Of_ADropIntoAListThatShowsTwice_AddsTheEntryUnderBothCards()
    {
        var scene = CreateSharedScene();
        var source = Modifier(scene, 0, 0);
        var shared = Entity(scene, 1);

        var moved = MoveOf(scene, source, SlotAt(scene, source, new ListPlace(((Entity)shared.Item!).ModifierManager, 1) { Action = DropAction.Copy }));

        // The modifier stays, and each card of the shared entity shows the marker of a copy.
        var entries = AllEntries(moved.Roots).Where(entry => ReferenceEquals(entry.Key.Model, source.Item)).ToArray();
        Assert.Equal(3, entries.Length);
        Assert.Same(source, entries[0].Node);
        Assert.Null(entries[1].Node);
        Assert.Null(entries[2].Node);
        Assert.All(entries.Skip(1), entry => Assert.Equal(source.Item!.GetType(), entry.NewItemType));
        // The modifier, the shared entity, then layer 2 of A.
        Assert.Same(scene.LayerOfA(1), entries[2].Key.Parent!.Parent!.Model);
        Assert.True(EntryOf(moved, scene.LayerNodeOfA(1)).IsExpanded);
    }

    // One open entry that shows the entities, then the cameras, of the first layer. The source is the first camera.
    private sealed class TwoListCase : IDisposable
    {
        public TwoListCase()
        {
            Scene = TreeFixtures.CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
            Entry = EntryOfEntitiesAndCameras(Scene);
            Entry.IsExpanded = true;
        }

        public Scene Scene { get; }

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
            move.Scene.Drop(move.Source, slot.Target, slot.Position);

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

    // The stack of A holds a filter, then two layers. The view hides the filter. The second layer moves before the first one.
    [Fact]
    public void Of_AStackWithAHiddenFilterAbove_PutsTheLayerAtThePlaceOfTheFirstLayer()
    {
        var scene = Opened(TreeFixtures.CreateScene([2, 1], AddAFilterOnTopOfA));
        var layers = Scene.LayersOf(scene.NodeA).Where(node => node.Item is Layer).ToArray();
        var source = layers[1];
        var target = layers[0];
        var shown = WithoutFilterEntries(TreeSnapshot.Of(scene.Tree.Roots));
        var entry = EntryOf(shown, source);
        var slot = new TreeSlot(target, DropPosition.Before, new TreeDropRules().PlaceOf(source, target, DropPosition.Before)!.Value, TreeKeys.Of(target));

        var moved = TreeMove.Of(shown, entry, slot);
        var place = TreeCountedTree.Of(shown, entry, TreeSizes.Default).PlaceOf(slot);

        Assert.Same(source, EntryOf(moved, TreeKeys.Of(scene.NodeA)).Children[0].Node);
        Assert.NotNull(place);
        Assert.Equal(PlaceByMoveOf(shown, entry, slot), place);
        Assert.Equal(TreeLayout.Of(shown, TreeSizes.Default).PlaceOf(EntryOf(shown, target).Key)!.Y, place.Y);
    }

    private static void AddAFilterOnTopOfA(Scene scene)
    {
        scene.A.LayerManager.Edits.AddItem(typeof(Blur));
        scene.A.LayerManager.Edits.MoveItemTo(scene.A.LayerManager.ManagerData.Items[^1], 0);
    }

    private static TreeSnapshot WithoutFilterEntries(TreeSnapshot snapshot) =>
        new(snapshot.Root with { Children = WithoutFilterEntries(snapshot.Root.Children) });

    private static IReadOnlyList<TreeEntry> WithoutFilterEntries(IReadOnlyList<TreeEntry> entries) =>
        entries.Where(entry => entry.Key.Model is not ITextureFilter)
            .Select(entry => entry with { Children = WithoutFilterEntries(entry.Children) })
            .ToArray();
}
