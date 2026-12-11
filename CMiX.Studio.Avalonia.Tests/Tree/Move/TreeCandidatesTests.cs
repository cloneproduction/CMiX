// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // The candidates of a drag and the near card of a candidate.
    public class TreeCandidatesTests
    {
        private readonly TreeDropRules service = new();

        // Layer 1 of A has two entities with modifiers, a camera and a filter. Layer 2 of A has only a filter.
        // B has an empty layer and a layer with one entity. Every empty list is closed.
        private static Scene CreateScene() => Opened(TreeFixtures.CreateScene([2, 2], Fill));

        // The second entity of layer 1 of A shows under layer 2 of A too.
        private static Scene CreateSharedScene() => Opened(TreeFixtures.CreateScene([2, 2], ShareAnEntity));

        private IReadOnlyList<TreeCandidate> CandidatesOf(Scene scene, TreeNode source)
        {
            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
            var candidates = new TreeCandidates(new TreeSlots(service), service, TreeSizes.Default);
            return candidates.Of(snapshot, snapshot.VisibleEntries().Single(entry => ReferenceEquals(entry.Node, source)));
        }

        // An entry with no node at the end of the list, as a copy that the live tree does not have yet.
        private static TreeSnapshot WithACopyEntry(TreeSnapshot live, TreeEntryKey list) =>
            new(live.Roots.Select(entry => WithACopyEntryIn(entry, list)).ToArray());

        private static TreeEntry WithACopyEntryIn(TreeEntry entry, TreeEntryKey list)
        {
            var children = entry.Children.Select(child => WithACopyEntryIn(child, list)).ToList();
            if (entry.Key.Equals(list))
                children.Add(new TreeEntry(new TreeEntryKey(new object(), entry.Key), null, entry.Depth + 1, false, false, false, []));

            return entry with { Children = children };
        }

        private static TreeEntry CopyEntryOf(TreeSnapshot snapshot) => snapshot.VisibleEntries().Single(entry => entry.Node == null);

        private TreeCandidates Candidates() => new(new TreeSlots(service), service, TreeSizes.Default);

        private IReadOnlyList<TreeSlot> SlotsOf(Scene scene, TreeNode source) =>
            new TreeSlots(service).Of(TreeSnapshot.Of(scene.Tree.Roots), source);

        private static TreePlace LivePlaceOf(Scene scene, TreeNode node) =>
            TreeLayout.Of(TreeSnapshot.Of(scene.Tree.Roots), TreeSizes.Default).PlaceOf(TreeKeys.Of(node))!;

        private static void AssertYAndDepth(TreePlace expected, TreePlace actual)
        {
            Assert.Equal(expected.Y, actual.Y);
            Assert.Equal(expected.Depth, actual.Depth);
        }

        private static bool IsInComposition(TreeSlot slot, Composition composition) =>
            ReferenceEquals(slot.ListPlace.List, composition.LayerManager)
            || composition.LayerManager.ManagerData.Items.OfType<Layer>().Any(layer => ReferenceEquals(slot.ListPlace.List, layer.ModelEntityManager));

        [Fact]
        public void Of_AnEntity_GivesOneCandidatePerLegalSlotInTreeOrder()
        {
            var scene = CreateScene();
            var source = Entity(scene, 0);

            var candidates = CandidatesOf(scene, source);

            Assert.Equal(SlotsOf(scene, source), candidates.Select(candidate => candidate.Slot));
        }

        [Fact]
        public void Of_ASlotBeforeTheFirstEntity_GivesThePlaceOfTheFirstEntity()
        {
            var scene = CreateScene();
            var first = Entity(scene, 0);

            var candidates = CandidatesOf(scene, Entity(scene, 1));

            var before = Assert.Single(candidates, candidate => ReferenceEquals(candidate.Slot.Target, first) && candidate.Slot.Position == DropPosition.Before);
            AssertYAndDepth(LivePlaceOf(scene, first), before.Place);
        }

        [Fact]
        public void Of_ASlotInAnotherComposition_GivesThePlaceOfTheMovedEntryInThatLayout()
        {
            var scene = CreateScene();
            var end = new ListPlace(LayerOfB(scene, 1).ModelEntityManager, 1);
            var entityOfB = Scene.Group<EntitiesGroup>(scene.LayerNodeOfB(1)).Children[0];
            var entriesThatLeave = 4;

            var candidates = CandidatesOf(scene, Entity(scene, 0));

            var place = Assert.Single(candidates, candidate => candidate.Slot.ListPlace == end).Place;
            var below = LivePlaceOf(scene, entityOfB);
            Assert.Equal(below.Y + (1 - entriesThatLeave) * TreeSizes.Default.Pitch, place.Y);
            Assert.Equal(below.Depth, place.Depth);
        }

        [Fact]
        public void Of_TheCurrentSlot_GivesThePlaceOfTheSource()
        {
            var scene = CreateScene();
            var source = Entity(scene, 1);

            var candidates = CandidatesOf(scene, source);

            var current = Assert.Single(candidates, candidate => ReferenceEquals(candidate.Slot.Target, source));
            AssertYAndDepth(LivePlaceOf(scene, source), current.Place);
        }

        [Fact]
        public void Of_ALayerThatSharesItems_GivesNoSlotInAnotherComposition()
        {
            var scene = CreateSharedScene();
            var source = scene.LayerNodeOfA(0);

            var candidates = CandidatesOf(scene, source);

            Assert.Contains(SlotsOf(scene, source), slot => IsInComposition(slot, scene.B));
            Assert.DoesNotContain(candidates, candidate => IsInComposition(candidate.Slot, scene.B));
            Assert.Contains(candidates, candidate => IsInComposition(candidate.Slot, scene.A));
        }

        [Fact]
        public void Of_ASnapshotWithAnEntryWithNoNode_SkipsThatEntry()
        {
            var scene = CreateScene();
            var snapshot = WithACopyEntry(TreeSnapshot.Of(scene.Tree.Roots), TreeKeys.Of(scene.Group<EntitiesGroup>(0)));
            var copy = CopyEntryOf(snapshot);

            var candidates = Candidates().Of(snapshot, snapshot.VisibleEntries().Single(entry => ReferenceEquals(entry.Node, Entity(scene, 0))));

            Assert.NotEmpty(candidates);
            Assert.DoesNotContain(candidates, candidate => candidate.Slot.ShownTarget.Equals(copy.Key));
        }

        [Fact]
        public void Of_ASourceWithNoNode_GivesNoCandidate()
        {
            var scene = CreateScene();
            var snapshot = WithACopyEntry(TreeSnapshot.Of(scene.Tree.Roots), TreeKeys.Of(scene.Group<EntitiesGroup>(0)));

            var candidates = Candidates().Of(snapshot, CopyEntryOf(snapshot));

            Assert.Empty(candidates);
        }

        [Fact]
        public void Of_AnItemOfALayerThatSharesIt_GivesNoSlotInAnotherComposition()
        {
            var scene = CreateSharedScene();
            var source = Entity(scene, 1);

            var candidates = CandidatesOf(scene, source);

            Assert.Contains(SlotsOf(scene, source), slot => IsInComposition(slot, scene.B));
            Assert.DoesNotContain(candidates, candidate => IsInComposition(candidate.Slot, scene.B));
            Assert.Contains(candidates, candidate => IsInComposition(candidate.Slot, scene.A));
        }

        // Layer 1 of A has three entities, layer 2 of A is a closed card, every other card is open.
        private static TreeDrag NearCardDrag(TreePress press)
        {
            var scene = TreeFixtures.CreateScene([2], s =>
            {
                for (var index = 0; index < 3; index++)
                    s.Layer.ModelEntityManager.AddItem(typeof(Entity));
            });
            TestServiceProviderFactory.ExpandAll(scene.Tree);
            scene.LayerNodeOfA(1).IsExpanded = false;
            var entity = scene.Group<EntitiesGroup>(0).Children[1];
            return TreeDrag.Start(scene.Tree, entity, press, new TreePick(TreeDragNumbers.Default), TreeSizes.Default);
        }

        [Fact]
        public void OfKey_EveryCandidate_IsTheNearCardOfAPointerAtThePlaceOfTheCandidate()
        {
            var press = new TreePress(new TreePoint(120, 0), 16, 3);
            var drag = NearCardDrag(press);

            foreach (var candidate in drag.Candidates)
            {
                var look = drag.PickCandidate(candidate)!;
                var atPlace = new TreePoint(press.Pointer.X, candidate.Place.Y + press.GrabOffsetY);

                Assert.Same(TreeNearCard.Of(look, press, atPlace), TreeNearCard.OfKey(look, press));
            }
        }
    }
}
