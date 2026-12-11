// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests.Areas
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
        public void SwapAreas_Split_RaisesFirstAndSecondWithBothChildrenInPlace()
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.25, first, second);
            var tree = new AreaTree(split);
            var raised = new List<string?>();
            split.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AreaSplit.First) || e.PropertyName == nameof(AreaSplit.Second))
                {
                    Assert.Same(second, split.First);
                    Assert.Same(first, split.Second);
                    raised.Add(e.PropertyName);
                }
            };

            tree.SwapAreas(split);

            Assert.Equal(new[] { nameof(AreaSplit.First), nameof(AreaSplit.Second) }, raised);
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
    }
}
