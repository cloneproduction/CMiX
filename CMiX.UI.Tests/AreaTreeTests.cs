// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests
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

        [Theory]
        [InlineData(AreaSide.First)]
        [InlineData(AreaSide.Second)]
        public void JoinArea_RootSplit_MakesTheKeptChildTheRoot(AreaSide keep)
        {
            var first = new AreaLeaf("Project");
            var second = new AreaLeaf("Inspector");
            var split = new AreaSplit(SplitDirection.Horizontal, 0.5, first, second);
            var tree = new AreaTree(split);

            var kept = tree.JoinArea(split, keep);

            AreaNode expected = second;
            if (keep == AreaSide.First)
            {
                expected = first;
            }

            Assert.Same(expected, kept);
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

            var kept = tree.JoinArea(nested, keep);

            AreaNode expected = bottom;
            if (keep == AreaSide.First)
            {
                expected = top;
            }

            Assert.Same(expected, kept);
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
    }
}
