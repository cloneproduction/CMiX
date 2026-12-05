// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Entity = CMiX.Core.Compositing.Entity;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // The snapshot of the tree, the keys of its entries, the hidden marks and the watch of the nodes.
    public class TreeSnapshotTests
    {
        // A composition with two layers. Every entry is open.
        private static Scene CreateOpenScene()
        {
            var scene = CreateScene([2]);
            OpenAll(scene);
            return scene;
        }

        private static void OpenAll(Scene scene)
        {
            foreach (var node in TreeWalk.AllEntries(scene.Tree.Roots))
                node.IsExpanded = true;
        }

        private static TreeEntry EntryOf(TreeSnapshot snapshot, TreeNode node) =>
            AllEntries(snapshot.Roots).Single(entry => ReferenceEquals(entry.Node, node));

        private static IEnumerable<TreeEntry> AllEntries(IEnumerable<TreeEntry> entries) =>
            entries.SelectMany(entry => AllEntries(entry.Children).Prepend(entry));

        [Fact]
        public void VisibleEntries_AnOpenTree_GivesTheEntriesInOrderWithTheirDepth()
        {
            var scene = CreateOpenScene();

            var entries = TreeSnapshot.Of(scene.Tree.Roots).VisibleEntries();

            var expected = new[] { scene.Tree.Roots[0], scene.NodeA, Scene.LayersOf(scene.NodeA), scene.LayerNodeOfA(0), scene.LayerNodeOfA(1) };
            Assert.Equal(expected, entries.Select(entry => entry.Node));
            Assert.Equal(new[] { 0, 1, 2, 3, 3 }, entries.Select(entry => entry.Depth));
            Assert.All(entries, entry => Assert.Equal(TreeWalk.DepthOf(entry.Node!), entry.Depth));
        }

        [Fact]
        public void VisibleEntries_AClosedCard_KeepsItsChildrenInTheSnapshotAndHidesThem()
        {
            var scene = CreateOpenScene();
            scene.NodeA.IsExpanded = false;

            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            var card = EntryOf(snapshot, scene.NodeA);
            Assert.True(card.IsCard);
            Assert.False(card.IsExpanded);
            Assert.Same(Scene.LayersOf(scene.NodeA), Assert.Single(card.Children).Node);
            Assert.Equal(2, card.Children[0].Children.Count);
            Assert.Equal(new[] { scene.Tree.Roots[0], scene.NodeA }, snapshot.VisibleEntries().Select(entry => entry.Node));
        }

        [Fact]
        public void AllEntries_AClosedCard_GivesTheEntriesUnderItInTreeOrder()
        {
            var scene = CreateOpenScene();
            scene.NodeA.IsExpanded = false;

            var entries = TreeSnapshot.Of(scene.Tree.Roots).AllEntries();

            var expected = new[] { scene.Tree.Roots[0], scene.NodeA, Scene.LayersOf(scene.NodeA), scene.LayerNodeOfA(0), scene.LayerNodeOfA(1) };
            Assert.Equal(expected, entries.Select(entry => entry.Node));
        }

        [Fact]
        public void EntryOf_ANodeUnderAClosedCard_GivesItsEntry()
        {
            var scene = CreateOpenScene();
            scene.NodeA.IsExpanded = false;

            var entry = TreeSnapshot.Of(scene.Tree.Roots).EntryOf(scene.LayerNodeOfA(1));

            Assert.Same(scene.LayerNodeOfA(1), entry?.Node);
            Assert.Equal(TreeKeys.Of(scene.LayerNodeOfA(1)), entry?.Key);
        }

        [Fact]
        public void EntryOf_AGroupWithNoItem_GivesNull()
        {
            var scene = CreateOpenScene();

            var entry = TreeSnapshot.Of(scene.Tree.Roots).EntryOf(scene.Group<EntitiesGroup>(0));

            Assert.Null(entry);
        }

        [Fact]
        public void Of_AGroupEntryWithNoItem_LeavesItOut()
        {
            var scene = CreateOpenScene();

            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            Assert.Equal(new[] { "Layers" }, EntryOf(snapshot, scene.NodeA).Children.Select(entry => entry.Node!.Header));
            var layer = EntryOf(snapshot, scene.LayerNodeOfA(0));
            Assert.Empty(layer.Children);
            Assert.True(layer.IsCard);
        }

        [Fact]
        public void Of_AGroupEntryWithItems_KeepsItAsTheParentOfItsItems()
        {
            var scene = CreateOpenScene();
            scene.Composition.TextureModifierManager.AddItem(typeof(Blur));
            var filters = Scene.Group<FiltersGroup>(scene.NodeA);

            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            Assert.Equal(new[] { "Layers", "Filters" }, EntryOf(snapshot, scene.NodeA).Children.Select(entry => entry.Node!.Header));
            var group = EntryOf(snapshot, filters);
            Assert.Equal(2, group.Depth);
            var filter = Assert.Single(group.Children);
            Assert.Same(filters.Children[0], filter.Node);
            Assert.Equal(3, filter.Depth);
        }

        [Fact]
        public void Of_AGroupEntryAndAnItemEntry_MarksOnlyTheGroupEntryAsAGroup()
        {
            var scene = CreateOpenScene();

            var snapshot = TreeSnapshot.Of(scene.Tree.Roots);

            Assert.True(EntryOf(snapshot, Scene.LayersOf(scene.NodeA)).IsGroup);
            Assert.False(EntryOf(snapshot, scene.NodeA).IsGroup);
            Assert.False(EntryOf(snapshot, scene.LayerNodeOfA(0)).IsGroup);
        }

        [Fact]
        public void Of_OneEntityUnderTwoLayers_GivesTwoEntries()
        {
            var scene = CreateOpenScene();
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
            scene.LayerOfA(1).ModelEntityManager.AddExistingItem(entity);

            var entries = AllEntries(TreeSnapshot.Of(scene.Tree.Roots).Roots).Where(entry => ReferenceEquals(entry.Node!.Item, entity)).ToArray();

            Assert.Equal(2, entries.Length);
            Assert.NotSame(entries[0].Node, entries[1].Node);
            Assert.Same(Scene.Group<EntitiesGroup>(scene.LayerNodeOfA(0)), entries[0].Node.Parent);
            Assert.Same(Scene.Group<EntitiesGroup>(scene.LayerNodeOfA(1)), entries[1].Node!.Parent);
        }

        [Fact]
        public void Of_OneEntityUnderTwoLayers_GivesTwoKeysOfOneModel()
        {
            var scene = CreateOpenScene();
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
            scene.LayerOfA(1).ModelEntityManager.AddExistingItem(entity);

            var entries = AllEntries(TreeSnapshot.Of(scene.Tree.Roots).Roots).Where(entry => ReferenceEquals(entry.Key.Model, entity)).ToArray();

            Assert.Equal(2, entries.Length);
            Assert.NotEqual(entries[0].Key, entries[1].Key);
            Assert.Equal(TreeKeys.Of(entries[0].Node!), entries[0].Key);
            Assert.Same(scene.LayerOfA(1).ModelEntityManager, entries[1].Key.Parent!.Model);
        }

        [Fact]
        public void Of_AnEntryAfterTheTreeIsMadeAgain_GivesAnEqualKey()
        {
            var scene = CreateOpenScene();
            var before = EntryOf(TreeSnapshot.Of(scene.Tree.Roots), scene.LayerNodeOfA(1)).Key;

            var again = CreateTree(scene.Provider);

            var layer = AllEntries(TreeSnapshot.Of(again.Roots).Roots).Single(entry => ReferenceEquals(entry.Key.Model, scene.LayerOfA(1)));
            Assert.NotSame(scene.LayerNodeOfA(1), layer.Node);
            Assert.Equal(before, layer.Key);
        }

        [Fact]
        public void IsHidden_AnEntryAtRest_IsFalse()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));
            var marks = new TreeMarks(null, null);

            Assert.False(marks.IsHidden(scene.LayerNodeOfA(0)));
            Assert.False(marks.IsHidden(scene.Group<EntitiesGroup>(0).Children[0]));
            Assert.False(marks.IsHidden(null));
        }

        [Fact]
        public void IsHidden_AHiddenLayer_IsTrueForTheLayerAndEveryEntryUnderIt()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));
            var marks = new TreeMarks(null, null);

            scene.Layer.PrefabService.Visibility.Value = true;

            Assert.True(marks.IsHidden(scene.LayerNodeOfA(0)));
            Assert.True(marks.IsHidden(scene.Group<EntitiesGroup>(0).Children[0]));
            Assert.False(marks.IsHidden(scene.LayerNodeOfA(1)));
        }

        // A watch of the default scene. Changes gives the number of its Changed events.
        private static (Scene Scene, TreeNodeWatch Watch, Func<int> Changes) Watched()
        {
            var scene = CreateScene();
            var watch = new TreeNodeWatch();
            var changes = 0;
            watch.Changed += (_, _) => changes++;
            watch.Watch(scene.Tree.Roots);
            return (scene, watch, () => changes);
        }

        [Fact]
        public void Watch_ADeepCardCloses_RaisesChanged()
        {
            var (scene, _, changes) = Watched();

            scene.LayerNodeOfA(0).IsExpanded = !scene.LayerNodeOfA(0).IsExpanded;

            Assert.Equal(1, changes());
        }

        [Fact]
        public void Watch_AnEntryComes_RaisesChanged()
        {
            var (scene, _, changes) = Watched();

            scene.A.LayerManager.AddItem(typeof(Layer));

            Assert.True(changes() > 0);
        }

        [Fact]
        public void Watch_ALayerIsHidden_RaisesHiddenChangedOnceAndNotChanged()
        {
            var (scene, watch, changes) = Watched();
            var hiddenChanges = 0;
            watch.HiddenChanged += (_, _) => hiddenChanges++;

            scene.Layer.PrefabService.Visibility.Value = true;

            Assert.Equal(1, hiddenChanges);
            Assert.Equal(0, changes());
        }

        [Fact]
        public void Unwatch_ACardCloses_RaisesNothing()
        {
            var (scene, watch, changes) = Watched();

            watch.Unwatch();

            scene.NodeA.IsExpanded = false;
            scene.A.LayerManager.AddItem(typeof(Layer));

            Assert.Equal(0, changes());
        }
    }
}
