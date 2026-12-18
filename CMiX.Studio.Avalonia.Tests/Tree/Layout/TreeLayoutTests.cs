// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Layout
{
    // The places of the entries, the arrangement that the tree shows and the window of the realized entries.
    public class TreeLayoutTests
    {
        // The nodes only give the identity of the entries. The tests build the entries by hand.
        private readonly TreeNode[] nodes = CreateScene([8]).All().ToArray();

        private TreeEntry Item(int node, int depth) => new(KeyOf(node), nodes[node], depth, false, false, false, []);

        private TreeEntry OpenCard(int node, int depth, params TreeEntry[] children) => new(KeyOf(node), nodes[node], depth, true, false, true, children);

        private TreeEntry ClosedCard(int node, int depth, params TreeEntry[] children) => new(KeyOf(node), nodes[node], depth, true, false, false, children);

        private static readonly double EntryHeight = TreeSizes.Default.EntryHeight;

        private static readonly double Gap = TreeSizes.Default.Gap;

        private static readonly double Pitch = TreeSizes.Default.Pitch;

        private static TreeLayout LayoutOf(params TreeEntry[] roots) => TreeLayout.Of(new TreeSnapshot(roots), TreeSizes.Default);

        private TreeEntryKey KeyOf(int node) => TreeKeys.Of(nodes[node]);

        private TreePlace PlaceOf(TreeLayout layout, int node) => Assert.IsType<TreePlace>(layout.PlaceOf(KeyOf(node)));

        [Fact]
        public void Of_EntriesInOrder_PutsEachEntryOnePitchBelowTheOneBefore()
        {
            var layout = LayoutOf(OpenCard(0, 0, Item(1, 1), Item(2, 1)), Item(3, 0));

            Assert.Equal(new[] { KeyOf(0), KeyOf(1), KeyOf(2), KeyOf(3) }, layout.Places.Select(place => place.Key));
            Assert.Equal(new[] { 0, Pitch, 2 * Pitch, 3 * Pitch }, layout.Places.Select(place => place.Y));
            Assert.All(layout.Places, place => Assert.Equal(EntryHeight, place.EntryHeight));
        }

        [Fact]
        public void Of_EntriesAtSeveralDepths_IndentsTheContentOneIndentPerDepth()
        {
            var layout = LayoutOf(OpenCard(0, 0, OpenCard(1, 1, Item(2, 2))));
            var indent = TreeSizes.Default.Indent;

            Assert.Equal(new[] { 0, 1, 2 }, layout.Places.Select(place => place.Depth));
            Assert.Equal(new[] { 0d, indent, 2 * indent }, layout.Places.Select(place => place.Indent));
        }

        [Fact]
        public void Of_AnOpenCard_EndsTheAreaAtTheBottomOfTheLastDescendant()
        {
            var layout = LayoutOf(OpenCard(0, 0, Item(1, 1), Item(2, 1)), Item(3, 0));

            var card = PlaceOf(layout, 0);
            Assert.Equal(2 * Pitch + EntryHeight, card.AreaHeight);
            Assert.Equal(PlaceOf(layout, 2).Y + EntryHeight, card.Y + card.AreaHeight);
            Assert.True(card.CanToggle);
            Assert.Equal(EntryHeight, PlaceOf(layout, 1).AreaHeight);
        }

        [Fact]
        public void Of_AnOpenCardThatEndsWithANestedOpenCard_EndsBothAreasAtTheBottomOfTheDeepestEntry()
        {
            var layout = LayoutOf(OpenCard(0, 0, Item(1, 1), OpenCard(2, 1, Item(3, 2), Item(4, 2))), Item(5, 0));

            var bottom = PlaceOf(layout, 4).Y + EntryHeight;
            var outer = PlaceOf(layout, 0);
            var inner = PlaceOf(layout, 2);
            Assert.Equal(bottom, outer.Y + outer.AreaHeight);
            Assert.Equal(bottom, inner.Y + inner.AreaHeight);
            Assert.Equal(bottom + Gap, PlaceOf(layout, 5).Y);
        }

        [Fact]
        public void Of_AClosedCard_GivesOneEntryAndNoPlaceToItsChildren()
        {
            var layout = LayoutOf(ClosedCard(0, 0, Item(1, 1), OpenCard(2, 1, Item(3, 2))), Item(4, 0));

            var card = PlaceOf(layout, 0);
            Assert.Equal(EntryHeight, card.AreaHeight);
            Assert.True(card.CanToggle);
            Assert.Null(layout.PlaceOf(KeyOf(1)));
            Assert.Null(layout.PlaceOf(KeyOf(2)));
            Assert.Null(layout.PlaceOf(KeyOf(3)));
            Assert.Equal(Pitch, PlaceOf(layout, 4).Y);
        }

        [Fact]
        public void Of_AnOpenCardWithNoChild_GivesOneEntryThatCanNotToggle()
        {
            var layout = LayoutOf(OpenCard(0, 0), Item(1, 0));

            var card = PlaceOf(layout, 0);
            Assert.Equal(EntryHeight, card.AreaHeight);
            Assert.False(card.CanToggle);
            Assert.False(PlaceOf(layout, 1).CanToggle);
            Assert.Equal(Pitch, PlaceOf(layout, 1).Y);
        }

        [Fact]
        public void Of_SeveralVisibleEntries_GivesATotalHeightOfThePitchesLessOneGap()
        {
            var layout = LayoutOf(OpenCard(0, 0, Item(1, 1), ClosedCard(2, 1, Item(3, 2))), Item(4, 0));

            Assert.Equal(4, layout.Places.Count);
            Assert.Equal(4 * Pitch - Gap, layout.TotalHeight);
        }

        [Fact]
        public void Of_AnEmptySnapshot_GivesNoPlaceAndNoHeight()
        {
            var layout = LayoutOf();

            Assert.Empty(layout.Places);
            Assert.Equal(0, layout.TotalHeight);
        }

        [Fact]
        public void PlaceOf_ASnapshotOfTheLiveTree_GivesTheVisibleEntriesTheirPlace()
        {
            var scene = CreateScene([2]);
            foreach (var node in TreeWalk.AllEntries(scene.Tree.Roots))
                node.IsExpanded = true;

            var layout = TreeLayout.Of(TreeSnapshot.Of(scene.Tree.Roots), TreeSizes.Default);

            Assert.Equal(5, layout.Places.Count);
            Assert.Equal(4 * Pitch, PlaceOf(layout, scene.LayerNodeOfA(1)).Y);
        }

        private static TreePlace PlaceOf(TreeLayout layout, TreeNode node) => Assert.IsType<TreePlace>(layout.PlaceOf(TreeKeys.Of(node)));

        [Fact]
        public void ArrangementOf_ATreeWithAClosedCard_GivesTheShownEntriesInOrderWithTheirPlaces()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));
            scene.LayerNodeOfA(0).IsExpanded = false;

            var arrangement = TreeArrangement.Of(scene.Tree.Roots, TreeSizes.Default, TreeSearchFilter.None);

            var shown = TreeSnapshot.Of(scene.Tree.Roots).VisibleEntries();
            Assert.Equal(shown.Select(entry => entry.Key), arrangement.Entries.Select(entry => entry.Key));
            Assert.Equal(arrangement.Entries.Select(entry => entry.Key), arrangement.Layout.Places.Select(place => place.Key));
            Assert.DoesNotContain(arrangement.Entries, entry => entry.Node is not null && entry.Node.Parent == scene.LayerNodeOfA(0));
        }

        [Fact]
        public void ArrangementOf_TheSizes_PlacesTheEntriesWithThem()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));
            var sizes = new TreeSizes(20, 4, 10);

            var arrangement = TreeArrangement.Of(scene.Tree.Roots, sizes, TreeSearchFilter.None);

            Assert.Equal(arrangement.Entries.Count * sizes.Pitch - sizes.Gap, arrangement.Layout.TotalHeight);
            Assert.All(arrangement.Layout.Places, place => Assert.Equal(place.Depth * 10d, place.Indent));
        }

        [Fact]
        public void Empty_Arrangement_HasNoEntriesAndNoHeight()
        {
            Assert.Empty(TreeArrangement.Empty.Entries);
            Assert.Equal(0, TreeArrangement.Empty.Layout.TotalHeight);
        }

        [Fact]
        public void Around_AView_AddsHalfAViewAboveAndBelow()
        {
            var window = TreeEntryWindow.Around(1000, 600);

            Assert.Equal(700, window.Top);
            Assert.Equal(1900, window.Bottom);
        }

        [Theory]
        [InlineData(670, 32, true)]
        [InlineData(1890, 32, true)]
        [InlineData(668, 32, false)]
        [InlineData(1900, 32, false)]
        public void Overlaps_AnEntry_IsTrueWhenAPartOfTheEntryIsInTheWindow(double top, double height, bool expected)
        {
            var window = new TreeEntryWindow(700, 1900);

            Assert.Equal(expected, window.Overlaps(top, height));
        }

        [Theory]
        [InlineData(1000, true)]
        [InlineData(1100, true)]
        [InlineData(1200, false)]
        [InlineData(800, false)]
        public void Holds_AScrolledView_IsTrueUntilAQuarterOfAViewIsLeft(double viewTop, bool expected)
        {
            var window = TreeEntryWindow.Around(1000, 600);

            Assert.Equal(expected, window.Holds(viewTop, 600));
        }

        [Fact]
        public void All_AnyEntry_OverlapsAndHolds()
        {
            Assert.True(TreeEntryWindow.All.Overlaps(1e9, 32));
            Assert.True(TreeEntryWindow.All.Holds(1e9, 600));
        }
    }
}
