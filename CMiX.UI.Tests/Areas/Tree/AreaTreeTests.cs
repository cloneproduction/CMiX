// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.UI.Tests.Areas.Tree
{
    public class AreaTreeTests
    {
        [Fact]
        public void SplitArea_RootLeaf_MakesTheSplitTheRootWithANewLeafOfTheSameKey()
        {
            var leaf = new AreaLeaf("Inspector");
            var tree = new AreaTree(leaf);

            var split = tree.SplitArea(leaf, SplitDirection.Horizontal);

            Assert.Same(split, tree.Root);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.5, split.Ratio);
            Assert.Same(leaf, split.First);
            var added = Assert.IsType<AreaLeaf>(split.Second);
            Assert.NotSame(leaf, added);
            Assert.Equal("Inspector", added.Key);
        }

        [Fact]
        public void SplitArea_NestedLeaf_KeepsTheRestOfTheTree()
        {
            var left = new AreaLeaf("Project");
            var right = new AreaLeaf("Inspector");
            var root = new AreaSplit(SplitDirection.Horizontal, 0.3, left, right);
            var tree = new AreaTree(root);

            var split = tree.SplitArea(right, SplitDirection.Vertical);

            Assert.Same(root, tree.Root);
            Assert.Equal(0.3, root.Ratio);
            Assert.Same(left, root.First);
            Assert.Same(split, root.Second);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(right, split.First);
            Assert.Equal("Inspector", Assert.IsType<AreaLeaf>(split.Second).Key);
        }

        [Fact]
        public void SplitAreaAt_ARatio_GivesTheSplitThatRatio()
        {
            var left = new AreaLeaf("Project");
            var right = new AreaLeaf("Inspector");
            var root = new AreaSplit(SplitDirection.Horizontal, 0.3, left, right);
            var tree = new AreaTree(root);

            var split = tree.SplitAreaAt(right, SplitDirection.Vertical, 0.25);

            Assert.Same(split, root.Second);
            Assert.Equal(0.25, split.Ratio);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(right, split.First);
            Assert.Equal("Inspector", Assert.IsType<AreaLeaf>(split.Second).Key);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(-0.1)]
        [InlineData(1.5)]
        [InlineData(double.NaN)]
        public void SplitAreaAt_ARatioThatIsNotAShare_ThrowsAndKeepsTheTree(double ratio)
        {
            var leaf = new AreaLeaf("Inspector");
            var tree = new AreaTree(leaf);

            Assert.Throws<ArgumentOutOfRangeException>(() => tree.SplitAreaAt(leaf, SplitDirection.Horizontal, ratio));

            Assert.Same(leaf, tree.Root);
        }

        [Theory]
        [InlineData(AreaSide.First)]
        [InlineData(AreaSide.Second)]
        public void JoinArea_RootSplit_MakesTheKeptChildTheRoot(AreaSide keep)
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.5, first, second);
            var tree = new AreaTree(split);

            tree.JoinArea(split, keep);

            AreaNode expected = second;
            if (keep == AreaSide.First)
            {
                expected = first;
            }

            Assert.Same(expected, tree.Root);
        }

        [Theory]
        [InlineData(AreaSide.First)]
        [InlineData(AreaSide.Second)]
        public void JoinArea_NestedSplit_PutsTheKeptChildInThePlaceOfTheSplit(AreaSide keep)
        {
            var left = new AreaLeaf("Project");
            var top = new AreaLeaf("Inspector");
            var bottom = new AreaLeaf("Sync");
            var nested = new AreaSplit(SplitDirection.Vertical, 0.5, top, bottom);
            var root = new AreaSplit(SplitDirection.Horizontal, 0.3, left, nested);
            var tree = new AreaTree(root);

            tree.JoinArea(nested, keep);

            AreaNode expected = bottom;
            if (keep == AreaSide.First)
            {
                expected = top;
            }

            Assert.Same(root, tree.Root);
            Assert.Same(left, root.First);
            Assert.Same(expected, root.Second);
        }

        [Fact]
        public void SwapAreas_Split_ExchangesTheChildrenAndTurnsTheRatio()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.25, first, second);
            var tree = new AreaTree(split);

            tree.SwapAreas(split);

            Assert.Same(split, tree.Root);
            Assert.Same(second, split.First);
            Assert.Same(first, split.Second);
            Assert.Equal(0.75, split.Ratio);
        }

        [Fact]
        public void MaximizeArea_ThenRestoreAreas_SetsThenClearsMaximizedAndKeepsTheRoot()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.5, first, second);
            var tree = new AreaTree(split);

            tree.MaximizeArea(second);

            Assert.Same(second, tree.Maximized);
            Assert.Same(split, tree.Root);

            tree.RestoreAreas();

            Assert.Null(tree.Maximized);
            Assert.Same(split, tree.Root);
        }

        [Fact]
        public void Operations_NodeOutsideTheTree_Throw()
        {
            var tree = new AreaTree(new AreaLeaf("Project"));
            var outsideLeaf = new AreaLeaf("Inspector");
            var outsideSplit = new AreaSplit(SplitDirection.Horizontal, 0.5, new AreaLeaf("A"), new AreaLeaf("B"));

            Assert.Throws<ArgumentException>(() => tree.SplitArea(outsideLeaf, SplitDirection.Vertical));
            Assert.Throws<ArgumentException>(() => tree.JoinArea(outsideSplit, AreaSide.First));
            Assert.Throws<ArgumentException>(() => tree.SwapAreas(outsideSplit));
            Assert.Throws<ArgumentException>(() => tree.MaximizeArea(outsideLeaf));
        }

        [Fact]
        public void Leaves_NestedSplits_ListTheLeavesInReadingOrder()
        {
            var left = new AreaLeaf("Tree");
            var top = new AreaLeaf("Inspector");
            var bottom = new AreaLeaf("Assets");
            var tree = new AreaTree(new AreaSplit(SplitDirection.Horizontal, 0.5, left, new AreaSplit(SplitDirection.Vertical, 0.5, top, bottom)));

            Assert.Equal(new[] { left, top, bottom }, tree.Leaves());
        }

        [Fact]
        public void Leaves_OneLeaf_ListThatLeaf()
        {
            var leaf = new AreaLeaf("Tree");

            Assert.Equal(new[] { leaf }, new AreaTree(leaf).Leaves());
        }

        [Fact]
        public void Edges_NestedSplits_ListTheSplitsInReadingOrder()
        {
            var inner = new AreaSplit(SplitDirection.Vertical, 0.5, new AreaLeaf("Inspector"), new AreaLeaf("Assets"));
            var root = new AreaSplit(SplitDirection.Horizontal, 0.5, new AreaLeaf("Tree"), inner);

            Assert.Equal(new[] { root, inner }, new AreaTree(root).Edges());
        }

        [Fact]
        public void Nodes_NestedSplits_ListEachSplitBeforeItsChildrenAndFirstBeforeSecond()
        {
            var left = new AreaLeaf("Tree");
            var top = new AreaLeaf("Inspector");
            var bottom = new AreaLeaf("Assets");
            var inner = new AreaSplit(SplitDirection.Vertical, 0.5, top, bottom);
            var root = new AreaSplit(SplitDirection.Horizontal, 0.5, left, inner);

            Assert.Equal(new AreaNode[] { root, left, inner, top, bottom }, new AreaTree(root).Nodes());
        }

        [Theory]
        [InlineData(AreaSide.First)]
        [InlineData(AreaSide.Second)]
        public void ChildAt_ASide_ReturnsTheChildOfThatSide(AreaSide side)
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.5, first, second);

            AreaNode expected = second;
            if (side == AreaSide.First)
            {
                expected = first;
            }

            Assert.Same(expected, split.ChildAt(side));
        }

        [Fact]
        public void SwapAreas_Split_HasBothChildrenInPlaceAtChanged()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.25, first, second);
            var tree = new AreaTree(split);
            var count = 0;
            tree.Changed += (_, _) =>
            {
                Assert.Same(second, split.First);
                Assert.Same(first, split.Second);
                count++;
            };

            tree.SwapAreas(split);

            Assert.True(count >= 1, "The swap raised no change.");
        }

        [Fact]
        public void ToggleMaximizeArea_TwoCalls_MaximizesTheAreaThenRestores()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var tree = new AreaTree(new AreaSplit(SplitDirection.Horizontal, 0.5, first, second));

            tree.ToggleMaximizeArea(second);

            Assert.Same(second, tree.Maximized);

            tree.ToggleMaximizeArea(first);

            Assert.Null(tree.Maximized);
        }

        [Theory]
        [InlineData(AreaSide.First)]
        [InlineData(AreaSide.Second)]
        public void CloseArea_AChildOfASplit_KeepsTheOtherChild(AreaSide side)
        {
            var left = new AreaLeaf("Project");
            var top = new AreaLeaf("Inspector");
            var bottom = new AreaLeaf("Sync");
            var nested = new AreaSplit(SplitDirection.Vertical, 0.5, top, bottom);
            var root = new AreaSplit(SplitDirection.Horizontal, 0.3, left, nested);
            var tree = new AreaTree(root);
            var closed = top;
            AreaNode kept = bottom;
            if (side == AreaSide.Second)
            {
                closed = bottom;
                kept = top;
            }

            tree.CloseArea(closed);

            Assert.Same(root, tree.Root);
            Assert.Same(kept, root.Second);
        }

        [Fact]
        public void CloseArea_TheRootArea_KeepsTheRoot()
        {
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);

            tree.CloseArea(leaf);

            Assert.Same(leaf, tree.Root);
        }

        [Fact]
        public void CloseArea_TheMaximizedArea_RestoresTheAreas()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var tree = new AreaTree(new AreaSplit(SplitDirection.Horizontal, 0.5, first, second));
            tree.MaximizeArea(second);

            tree.CloseArea(second);

            Assert.Same(first, tree.Root);
            Assert.Null(tree.Maximized);
        }

        [Fact]
        public void CanClose_TheRootAndAChildOfASplit_IsFalseThenTrue()
        {
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);

            Assert.False(tree.CanClose(leaf));

            tree.SplitArea(leaf, SplitDirection.Horizontal);

            Assert.True(tree.CanClose(leaf));
        }

        // A tree of two leaves side by side, and the count of its Changed events.
        private sealed class ChangedScene
        {
            public ChangedScene()
            {
                First = new AreaLeaf("Project");
                Second = new AreaLeaf("Inspector");
                Split = new AreaSplit(SplitDirection.Horizontal, 0.5, First, Second);
                Tree = new AreaTree(Split);
                Tree.Changed += (_, _) => Count++;
            }

            public AreaLeaf First { get; }
            public AreaLeaf Second { get; }
            public AreaSplit Split { get; }
            public AreaTree Tree { get; }
            public int Count { get; private set; }
        }

        [Fact]
        public void Changed_SplitArea_IsRaisedOnce()
        {
            var scene = new ChangedScene();

            scene.Tree.SplitArea(scene.Second, SplitDirection.Vertical);

            Assert.Equal(1, scene.Count);
        }

        [Fact]
        public void Changed_JoinArea_IsRaisedOnce()
        {
            var scene = new ChangedScene();

            scene.Tree.JoinArea(scene.Split, AreaSide.First);

            Assert.Equal(1, scene.Count);
        }

        [Fact]
        public void Changed_SwapAreas_IsRaised()
        {
            var scene = new ChangedScene();

            scene.Tree.SwapAreas(scene.Split);

            Assert.True(scene.Count >= 1);
        }

        [Fact]
        public void Changed_Ratio_IsRaisedOnce()
        {
            var scene = new ChangedScene();

            scene.Split.Ratio = 0.7;

            Assert.Equal(1, scene.Count);
        }

        [Fact]
        public void Changed_Key_IsRaisedOnce()
        {
            var scene = new ChangedScene();

            scene.Second.Key = "Assets";

            Assert.Equal(1, scene.Count);
        }

        [Fact]
        public void Changed_Direction_IsRaisedOnce()
        {
            var scene = new ChangedScene();

            scene.Split.Direction = SplitDirection.Vertical;

            Assert.Equal(1, scene.Count);
        }

        [Fact]
        public void Changed_MaximizeAreaThenRestoreAreas_IsNotRaised()
        {
            var scene = new ChangedScene();

            scene.Tree.MaximizeArea(scene.First);
            scene.Tree.RestoreAreas();

            Assert.Equal(0, scene.Count);
        }

        [Fact]
        public void Changed_KeyOfALeafThatLeftTheTree_IsNotRaised()
        {
            var scene = new ChangedScene();
            scene.Tree.JoinArea(scene.Split, AreaSide.First);
            var countAfterJoin = scene.Count;

            scene.Second.Key = "Assets";

            Assert.Equal(countAfterJoin, scene.Count);
        }

        [Fact]
        public void CloseArea_AnAreaThatLeftTheTree_DoesNothing()
        {
            var scene = new ChangedScene();
            scene.Tree.JoinArea(scene.Split, AreaSide.First);
            var count = scene.Count;

            Assert.False(scene.Tree.CanClose(scene.Second));
            scene.Tree.CloseArea(scene.Second);

            Assert.Same(scene.First, scene.Tree.Root);
            Assert.Equal(count, scene.Count);
        }

        // A leaf beside a stacked split of a leaf and a split of two leaves.
        private sealed class DeepScene
        {
            public DeepScene()
            {
                Deepest = new AreaSplit(SplitDirection.Horizontal, 0.5, Assets, Sync);
                Inner = new AreaSplit(SplitDirection.Vertical, 0.5, Inspector, Deepest);
                Root = new AreaSplit(SplitDirection.Horizontal, 0.3, Project, Inner);
                Tree = new AreaTree(Root);
                Tree.Changed += (_, _) =>
                {
                    Count++;
                    AssertParents();
                };
            }

            public AreaLeaf Project { get; } = new("Project");
            public AreaLeaf Inspector { get; } = new("Inspector");
            public AreaLeaf Assets { get; } = new("Assets");
            public AreaLeaf Sync { get; } = new("Sync");
            public AreaSplit Deepest { get; }
            public AreaSplit Inner { get; }
            public AreaSplit Root { get; }
            public AreaTree Tree { get; }
            public int Count { get; private set; }

            // Each node of the tree has the split that holds it as its parent.
            private void AssertParents()
            {
                Assert.Null(Tree.Root.Parent);
                foreach (var split in Tree.Nodes().OfType<AreaSplit>())
                {
                    Assert.Same(split, split.First.Parent);
                    Assert.Same(split, split.Second.Parent);
                }
            }

            // Changes a property of the node. Returns how often the tree raised Changed.
            public int Touch(AreaNode node)
            {
                var before = Count;
                if (node is AreaLeaf leaf)
                {
                    leaf.Key += "!";
                }
                else
                {
                    ((AreaSplit)node).Ratio = 0.8;
                }

                return Count - before;
            }
        }

        public static TheoryData<string> Operations => new()
        {
            "split root", "split deep", "join root first", "join root second", "join inner first", "join inner second", "join deepest",
            "swap root", "swap deepest", "close project", "close inspector", "close sync",
        };

        private static void Run(DeepScene scene, string operation)
        {
            switch (operation)
            {
                case "split root": scene.Tree.JoinArea(scene.Root, AreaSide.First); scene.Tree.SplitArea(scene.Project, SplitDirection.Vertical); break;
                case "split deep": scene.Tree.SplitArea(scene.Sync, SplitDirection.Vertical); break;
                case "join root first": scene.Tree.JoinArea(scene.Root, AreaSide.First); break;
                case "join root second": scene.Tree.JoinArea(scene.Root, AreaSide.Second); break;
                case "join inner first": scene.Tree.JoinArea(scene.Inner, AreaSide.First); break;
                case "join inner second": scene.Tree.JoinArea(scene.Inner, AreaSide.Second); break;
                case "join deepest": scene.Tree.JoinArea(scene.Deepest, AreaSide.Second); break;
                case "swap root": scene.Tree.SwapAreas(scene.Root); break;
                case "swap deepest": scene.Tree.SwapAreas(scene.Deepest); break;
                case "close project": scene.Tree.CloseArea(scene.Project); break;
                case "close inspector": scene.Tree.CloseArea(scene.Inspector); break;
                case "close sync": scene.Tree.CloseArea(scene.Sync); break;
                default: throw new ArgumentOutOfRangeException(nameof(operation), operation, "No such operation.");
            }
        }

        // The scene checks the parents at each Changed. A node that stays raises Changed once, and a node that left raises nothing.
        [Theory]
        [MemberData(nameof(Operations))]
        public void Changed_AfterAnOperation_IsRaisedOnceByEachNodeOfTheTreeAndByNoOther(string operation)
        {
            var scene = new DeepScene();
            var all = new HashSet<AreaNode>(scene.Tree.Nodes());

            Run(scene, operation);

            Assert.True(scene.Count > 0, "The operation raised no change.");
            var live = scene.Tree.Nodes();
            all.UnionWith(live);
            foreach (var node in all)
            {
                var expected = 0;
                if (live.Contains(node))
                {
                    expected = 1;
                }

                Assert.Equal(expected, scene.Touch(node));
            }
        }
    }
}
