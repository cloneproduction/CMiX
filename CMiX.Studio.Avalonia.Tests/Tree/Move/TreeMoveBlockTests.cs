// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Entities;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;
using static CMiX.Studio.Avalonia.Tests.Tree.Move.TreeMoveTests;
using Layer = CMiX.Core.Compositing.Layer;
using Scene = CMiX.Studio.Avalonia.Tests.Support.TreeFixtures.Scene;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // The move of a block of entries against the real block drop, and the blocks that a list refuses.
    // The scenes are the scenes of TreeMoveTests.
    public class TreeMoveBlockTests
    {
        private static readonly string[] Blocks =
            { "two entities", "an entity of each composition", "two modifiers of one entity", "modifiers of two entities", "two layers" };

        public static TheoryData<string, string> ScenesAndBlocks
        {
            get
            {
                var data = new TheoryData<string, string>();
                foreach (var scene in new[] { "plain", "closed", "shared entity", "shared card" })
                    foreach (var block in Blocks)
                        data.Add(scene, block);

                return data;
            }
        }

        private sealed record BlockNodes(TreeNode[] Nodes, int PressedIndex);

        // The nodes are in tree order.
        private static BlockNodes BlockNodesOf(Scene scene, string name) => name switch
        {
            "two entities" => new(new[] { Entity(scene, 0), Entity(scene, 1) }, 1),
            "an entity of each composition" => new(new[] { Entity(scene, 0), EntityOfB(scene) }, 1),
            "two modifiers of one entity" => new(new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) }, 1),
            "modifiers of two entities" => new(new[] { Modifier(scene, 0, 0), Modifier(scene, 1, 0) }, 0),
            _ => new(new[] { scene.LayerNodeOfA(0), scene.LayerNodeOfB(1) }, 0)
        };

        private static TreeBlock BlockOf(TreeSnapshot snapshot, BlockNodes nodes)
        {
            var entries = nodes.Nodes.Select(node => EntryOf(snapshot, node)).ToArray();
            return new TreeBlock(entries, entries[nodes.PressedIndex]);
        }

        private static IReadOnlyList<TreeSlot> SlotsOf(TreeSnapshot snapshot, TreeBlock block)
        {
            var service = new TreeDropRules();
            return new TreeCandidates(new TreeSlots(service), service, TreeSizes.Default).SlotsOf(snapshot, block);
        }

        private static TreePlace? PlaceByMoveOf(TreeSnapshot snapshot, TreeBlock block, TreeSlot slot)
        {
            var moved = TreeMove.Of(snapshot, block, slot);
            return moved.EntryOf(block.Pressed.Node!) is { } entry ? TreeLayout.Of(moved, TreeSizes.Default).PlaceOf(entry.Key) : null;
        }

        [Theory]
        [MemberData(nameof(ScenesAndBlocks))]
        public void PlaceOf_EverySlotOfABlock_EqualsThePlaceOfThePressedEntryInTheLayoutOfTheMove(string sceneName, string blockName)
        {
            var scene = SceneOf(sceneName);
            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
            var block = BlockOf(snapshot, BlockNodesOf(scene, blockName));
            var slots = SlotsOf(snapshot, block);

            var places = slots.Select(TreeCountedTree.Of(snapshot, block, TreeSizes.Default).PlaceOf).ToArray();

            Assert.NotEmpty(slots);
            Assert.Equal(slots.Select(slot => PlaceByMoveOf(snapshot, block, slot)), places);
        }

        public static TheoryData<string> BlockNames => new(Blocks);

        // The real tree opens the entries of a moved card. The view restores them after the drop.
        private static Shown[] ShownEntriesOutsideTheBlock(TreeSnapshot snapshot, IReadOnlyList<IControl> block) =>
            snapshot.VisibleEntries().Where(entry => !block.Any(item => IsUnder(entry.Key.Parent, item))).Select(entry => new Shown(entry.Key, entry.Depth)).ToArray();

        [Theory]
        [MemberData(nameof(BlockNames))]
        public void Of_EverySlotOfABlock_GivesTheEntriesOfTheRealBlockDrop(string name)
        {
            var first = CreateScene();
            var firstSnapshot = TreeSnapshot.Of(first.Tree.Roots);
            var count = SlotsOf(firstSnapshot, BlockOf(firstSnapshot, BlockNodesOf(first, name))).Count;
            for (var index = 0; index < count; index++)
            {
                var scene = CreateScene();
                var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
                var nodes = BlockNodesOf(scene, name);
                var block = BlockOf(snapshot, nodes);
                var slot = SlotsOf(snapshot, block)[index];
                var items = nodes.Nodes.Select(node => node.Item!).ToArray();

                var expected = ShownEntriesOutsideTheBlock(TreeMove.Of(snapshot, block, slot), items);
                scene.Tree.DropBlock(nodes.Nodes, nodes.Nodes[nodes.PressedIndex], slot.Target, slot.Position);

                Assert.Equal(expected, ShownEntriesOutsideTheBlock(TreeSnapshot.Of(scene.Tree.Roots), items));
            }

            Assert.True(count > 1, name);
        }

        private static IReadOnlyList<IControl> EntitiesOf(Layer layer) => layer.ModelEntityManager.ManagerData.Items;

        // The second entity is shared with layer 2 of A, so it cannot go to B.
        [AvaloniaFact]
        public void DropBlock_ABlockWithASharedEntity_MovesNoEntryAndAddsAWarning()
        {
            var scene = CreateSharedScene();
            var notices = scene.Provider.GetRequiredService<NoticeLog>();
            var nodes = new[] { Entity(scene, 0), Entity(scene, 1) };
            var items = nodes.Select(node => node.Item!).ToArray();
            var header = nodes[1].Header;
            var other = EntityOfB(scene).Item!;

            scene.Tree.DropBlock(nodes, nodes[0], EntityOfB(scene), DropPosition.Before);

            Assert.Equal(items, EntitiesOf(scene.LayerOfA(0)));
            Assert.Equal(new[] { other }, EntitiesOf(LayerOfB(scene, 1)));
            var notice = Assert.IsType<Notice>(notices.Latest);
            Assert.Equal(NoticeLevel.Warning, notice.Level);
            Assert.Contains(header, notice.Text);
        }

        [Fact]
        public void SlotsOf_ABlockWithASharedEntity_OffersNoSlotInTheOtherComposition()
        {
            var scene = CreateSharedScene();
            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            var slots = SlotsOf(snapshot, BlockOf(snapshot, new BlockNodes(new[] { Entity(scene, 0), Entity(scene, 1) }, 0)));

            Assert.NotEmpty(slots);
            Assert.DoesNotContain(slots, slot => ReferenceEquals(TreeEntryOrder.CompositionOf(slot.Target), scene.NodeB));
        }

        // A light takes the translate modifier and refuses the scale modifier.
        private static TreeNode ModifiersOfALightOfB(Scene scene)
        {
            LayerOfB(scene, 1).LightManager.AddItem(typeof(LightEntity));
            var light = Scene.Group<LightsGroup>(scene.LayerNodeOfB(1)).Children[0];
            light.IsExpanded = true;
            return Scene.Group<ModifiersGroup>(light);
        }

        [Fact]
        public void DropBlock_ABlockWithAnEntryThatTheListRefuses_MovesNoEntry()
        {
            var scene = CreateScene();
            var modifiers = ModifiersOfALightOfB(scene);
            var nodes = new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) };
            var items = nodes.Select(node => node.Item!).ToArray();
            var entity = (Entity)EntitiesOf(scene.LayerOfA(0))[0];

            scene.Tree.DropBlock(nodes, nodes[0], modifiers, DropPosition.Inside);

            Assert.Equal(items, entity.ModifierManager.ManagerData.Items);
            Assert.Empty(modifiers.ChildManager!.ManagerData.Items);
        }

        [Fact]
        public void DropBlock_ABlockWithAnEntryThatTheListRefuses_LeavesTheStackEmpty()
        {
            var scene = CreateScene();
            var modifiers = ModifiersOfALightOfB(scene);
            var nodes = new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) };
            scene.ClearUndo();

            scene.Tree.DropBlock(nodes, nodes[0], modifiers, DropPosition.Inside);

            Assert.Equal(0, UndoCounts.StepsOf(scene.Undo));
            Assert.False(scene.Undo.CanRedo);
        }

        [Fact]
        public void DropBlock_ABlockWithAnEntryThatTheListRefuses_SendsNothing()
        {
            var scene = CreateScene();
            var modifiers = ModifiersOfALightOfB(scene);
            var nodes = new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) };
            var recorder = new RecordingMessageSender();
            scene.Provider.GetRequiredService<ControlMessenger>().Register(recorder);

            scene.Tree.DropBlock(nodes, nodes[0], modifiers, DropPosition.Inside);

            Assert.Empty(recorder.Outgoing);
        }

        [Fact]
        public void DropBlock_TwoModifiersToAnotherEntity_SendsOneMessage()
        {
            var scene = CreateScene();
            var nodes = new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) };
            var recorder = new RecordingMessageSender();
            scene.Provider.GetRequiredService<ControlMessenger>().Register(recorder);

            scene.Tree.DropBlock(nodes, nodes[0], Modifier(scene, 1, 0), DropPosition.Before);

            Assert.Equal(3, ((Entity)EntitiesOf(scene.LayerOfA(0))[1]).ModifierManager.ManagerData.Items.Count);
            Assert.IsType<MessageTransaction>(Assert.Single(recorder.Outgoing));
        }

        [Fact]
        public void SlotsOf_ABlockWithAnEntryThatTheListRefuses_OffersNoSlotOnTheLight()
        {
            var scene = CreateScene();
            var modifiers = ModifiersOfALightOfB(scene);
            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            var slots = SlotsOf(snapshot, BlockOf(snapshot, new BlockNodes(new[] { Modifier(scene, 0, 0), Modifier(scene, 0, 1) }, 0)));

            Assert.NotEmpty(slots);
            Assert.DoesNotContain(slots, slot => ReferenceEquals(slot.ListPlace.List, modifiers.ChildManager));
        }

        [Fact]
        public void Of_ABlockOfThreeEntitiesDroppedIntoAnotherLayer_ShowsTheEntriesInTreeOrderAtTheSlot()
        {
            var scene = TreeFixtures.CreateScene([2], AddThreeEntitiesAndOne);
            foreach (var node in scene.All())
                node.IsExpanded = true;
            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
            var entities = scene.Group<EntitiesGroup>(0).Children.ToArray();
            var target = scene.Group<EntitiesGroup>(1).Children[0];
            var block = BlockOf(snapshot, new BlockNodes(entities, 1));
            var slot = SlotsOf(snapshot, block).Single(slot => ReferenceEquals(slot.Target, target) && slot.Position == DropPosition.Before);

            var moved = TreeMove.Of(snapshot, block, slot);

            var holder = TreeKeys.Of(scene.Group<EntitiesGroup>(1));
            var items = entities.Select(entity => (object)entity.Item!).Append(target.Item!);
            Assert.Equal(items, EntryOf(moved, holder).Children.Select(entry => entry.Key.Model));
            Assert.DoesNotContain(EntryOf(moved, TreeKeys.Of(scene.LayerNodeOfA(0))).Children, entry => ReferenceEquals(entry.Key.Model, scene.Layer.ModelEntityManager));
        }

        private static void AddThreeEntitiesAndOne(Scene scene)
        {
            for (var index = 0; index < 3; index++)
                scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            scene.LayerOfA(1).ModelEntityManager.AddItem(typeof(Entity));
        }
    }
}
