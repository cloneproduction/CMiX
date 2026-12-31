// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Layout;

public class TreeSlotsTests
{
    private readonly TreeDropRules service = new();

    // Layer 1 of A has two entities with modifiers, a camera and a filter. Layer 2 of A has only a filter.
    // B has an empty layer and a layer with one entity. Every entry is open.
    private static Scene CreateOpenScene()
    {
        var scene = CreateScene([2, 2], Fill);
        foreach (var node in scene.All())
            node.IsExpanded = true;

        return scene;
    }

    // The second entity of layer 1 of A shows under layer 2 of A too. Every entry is open.
    private static Scene CreateOpenSharedScene()
    {
        var scene = CreateScene([2, 2], ShareAnEntity);
        foreach (var node in scene.All())
            node.IsExpanded = true;

        return scene;
    }

    // The drop into the modifiers of the shared entity gives its second entry a child with no node.
    private TreeSnapshot MovedIntoTheSharedEntity(Scene scene, TreeNode source)
    {
        var live = TreeSnapshot.Of(scene.Tree.Roots);
        var place = new ListPlace(((Entity)Entity(scene, 0, 1).Item!).ModifierManager, 1) { Action = DropAction.Copy };
        var slot = new TreeSlots(service).Of(live, source).Single(found => found.ListPlace == place);
        return TreeMove.Of(live, live.VisibleEntries().Single(entry => ReferenceEquals(entry.Node, source)), slot);
    }

    private static TreeNode Entity(Scene scene, int layer, int index) => scene.Rows<EntitiesGroup>(layer)[index];

    private IReadOnlyList<TreeSlot> SlotsOf(Scene scene, TreeNode source) =>
        new TreeSlots(service).Of(TreeSnapshot.Of(scene.Tree.Roots), source);

    [Fact]
    public void Of_AnEntity_GivesASlotInEveryOpenLayerAndInALayerWithNoEntity()
    {
        var scene = CreateOpenScene();

        var slots = SlotsOf(scene, Entity(scene, 0, 0));

        var lists = slots.Select(slot => slot.ListPlace.List).Distinct().ToArray();
        Assert.Contains(scene.LayerOfA(0).ModelEntityManager, lists);
        Assert.Contains(scene.LayerOfA(1).ModelEntityManager, lists);
        Assert.Contains(LayerOfB(scene, 0).ModelEntityManager, lists);
        Assert.Contains(LayerOfB(scene, 1).ModelEntityManager, lists);
        // Layer 2 of A has a filter and no entity: the slot is inside the layer.
        var layer = scene.LayerNodeOfA(1);
        Assert.Contains(new TreeSlot(layer, DropPosition.Inside, new ListPlace(scene.LayerOfA(1).ModelEntityManager, 0), TreeKeys.Of(layer)), slots);
    }

    [Fact]
    public void Of_AClosedCardWithEntries_GivesNoSlotInsideIt()
    {
        var scene = CreateOpenScene();
        scene.LayerNodeOfA(1).IsExpanded = false;

        var slots = SlotsOf(scene, Entity(scene, 0, 0));

        Assert.DoesNotContain(slots, slot => ReferenceEquals(slot.ListPlace.List, scene.LayerOfA(1).ModelEntityManager));
        Assert.DoesNotContain(slots, slot => slot.Target.IsOrIsUnder(scene.LayerNodeOfA(1)) && !ReferenceEquals(slot.Target, scene.LayerNodeOfA(1)));
    }

    [Fact]
    public void Of_ALayerNextToAClosedCardWithEntries_GivesTheSlotsBeforeAndAfterIt()
    {
        var scene = CreateOpenScene();
        var closed = scene.LayerNodeOfA(1);
        closed.IsExpanded = false;

        var slots = SlotsOf(scene, scene.LayerNodeOfB(0));

        Assert.Contains(new TreeSlot(closed, DropPosition.Before, new ListPlace(scene.A.LayerManager, 1), TreeKeys.Of(closed)), slots);
        Assert.Contains(new TreeSlot(closed, DropPosition.After, new ListPlace(scene.A.LayerManager, 2), TreeKeys.Of(closed)), slots);
    }

    [Fact]
    public void Of_ACardWithEntries_GivesNoSlotInsideTheSource()
    {
        var scene = CreateOpenScene();
        var source = scene.LayerNodeOfA(0);

        var slots = SlotsOf(scene, source);

        var own = Assert.Single(slots, slot => slot.Target.IsOrIsUnder(source));
        Assert.Same(source, own.Target);
        Assert.DoesNotContain(slots, slot => ReferenceEquals(slot.ListPlace.List, scene.LayerOfA(0).ModelEntityManager));
    }

    [Fact]
    public void Of_AnEntity_KeepsTheCurrentSlotOnce()
    {
        var scene = CreateOpenScene();
        var source = Entity(scene, 0, 1);
        var current = new ListPlace(scene.LayerOfA(0).ModelEntityManager, 1);

        var slots = SlotsOf(scene, source);

        Assert.Equal(new TreeSlot(source, DropPosition.Before, current, TreeKeys.Of(source)), Assert.Single(slots, slot => slot.ListPlace == current));
    }

    [Fact]
    public void Of_SlotsWithOneListPlace_KeepTheDeepestEntry()
    {
        var scene = CreateOpenScene();
        var layer = scene.LayerNodeOfB(1);
        var end = new ListPlace(LayerOfB(scene, 1).ModelEntityManager, 1);

        var slots = SlotsOf(scene, Entity(scene, 0, 0));

        Assert.True(service.CanDrop(Entity(scene, 0, 0), layer, DropPosition.Inside));
        Assert.Equal(slots.Count, slots.Select(slot => slot.ListPlace).Distinct().Count());
        var last = Scene.Rows<EntitiesGroup>(layer)[0];
        Assert.Equal(new TreeSlot(last, DropPosition.After, end, TreeKeys.Of(last)), Assert.Single(slots, slot => slot.ListPlace == end));
    }

    [Fact]
    public void Of_AfterAnEntryAndBeforeTheNext_KeepsBefore()
    {
        var scene = CreateOpenScene();
        var translate = Modifier(scene, 0, 0);
        var scale = Modifier(scene, 0, 1);

        var slots = SlotsOf(scene, Modifier(scene, 1, 0));

        Assert.True(service.CanDrop(Modifier(scene, 1, 0), translate, DropPosition.After));
        Assert.DoesNotContain(slots, slot => ReferenceEquals(slot.Target, translate) && slot.Position == DropPosition.After);
        Assert.Contains(slots, slot => ReferenceEquals(slot.Target, scale) && slot.Position == DropPosition.Before);
    }

    [Fact]
    public void Of_AComposition_GivesASlotInsideAnEntityOfAnotherCompositionOnly()
    {
        var scene = CreateOpenScene();
        var entity = Entity(scene, 0, 0);
        var entityOfB = EntityOfB(scene);

        var slots = SlotsOf(scene, scene.NodeA);

        Assert.False(service.CanDrop(scene.NodeA, entity, DropPosition.Inside));
        Assert.DoesNotContain(slots, slot => ReferenceEquals(slot.Target, entity));
        var worn = Assert.Single(slots, slot => ReferenceEquals(slot.Target, entityOfB) && slot.Position == DropPosition.Inside);
        Assert.Equal(DropAction.Wear, worn.ListPlace.Action);
    }

    [Fact]
    public void Of_ASnapshotWithAnEntryWithNoNode_SkipsThatEntry()
    {
        var scene = CreateOpenSharedScene();
        var source = Modifier(scene, 0, 0);
        var moved = MovedIntoTheSharedEntity(scene, source);
        var noNode = AllEntries(moved.Roots).Where(entry => entry.Node is null).ToArray();

        var slots = new TreeSlots(service).Of(moved, source);

        Assert.NotEmpty(noNode);
        Assert.NotEmpty(slots);
        Assert.DoesNotContain(slots, slot => noNode.Any(entry => slot.ShownTarget.Equals(entry.Key)));
    }

    [Fact]
    public void Of_AnOpenTree_GivesEveryPlaceThatTheTreeAccepts()
    {
        var scene = CreateOpenScene();
        var sources = new[]
        {
            scene.NodeA, scene.LayerNodeOfA(0), Entity(scene, 0, 0), Modifier(scene, 1, 0),
            Scene.Rows<CamerasGroup>(scene.LayerNodeOfA(0))[0], Scene.Rows<FiltersGroup>(scene.LayerNodeOfA(1))[0]
        };

        foreach (var source in sources)
        {
            var mine = SlotsOf(scene, source).Select(slot => slot.ListPlace).ToHashSet();
            var current = new ListPlace(source.Owner!, source.Owner!.ManagerData.Items.IndexOf(source.Item!));
            var theirs = AcceptedPlacesOf(scene, source).Append(current).ToHashSet();

            Assert.True(theirs.SetEquals(mine), source.Header);
        }
    }

    // The place of every drop before, inside and after a shown entry that the tree accepts.
    private IEnumerable<ListPlace> AcceptedPlacesOf(Scene scene, TreeNode source)
    {
        foreach (var target in scene.Tree.VisibleNodes())
            foreach (var position in new[] { DropPosition.Before, DropPosition.Inside, DropPosition.After })
                if (scene.Tree.Drag.CanDrop(source, target, position))
                    yield return service.PlaceOf(source, target, position)!.Value;
    }
}
