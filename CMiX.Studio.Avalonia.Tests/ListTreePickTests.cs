// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Drop;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Move;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using CMiX.UI.Rows;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.ListTreeScenes;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests
{
    // The press on a row, the rule of a press, the nearest pick and its hysteresis.
    public class ListTreePickTests
    {
        private readonly ListTreePick pick = new(ListTreeDragNumbers.Default);

        // Layer 1 of A has two entities and a filter. Layer 2 of A has only a filter. Every empty list is closed.
        private static Scene CreateScene() => Opened(TreeFixtures.CreateScene([2], Fill));

        private static void Fill(Scene scene)
        {
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            scene.LayerOfA(0).TextureModifierManager.AddItem(typeof(Blur));
            scene.LayerOfA(1).TextureModifierManager.AddItem(typeof(Blur));
        }

        private static TreeNode FilterOfTheSecondLayer(Scene scene) => scene.Group<FiltersGroup>(1).Children[0];

        private static IReadOnlyList<ListTreeCandidate> CandidatesOf(Scene scene, TreeNode source)
        {
            var service = new TreeDropRules();
            var snapshot = ListTreeSnapshot.Of(scene.Tree.Roots);
            var candidates = new ListTreeCandidates(new ListTreeSlots(service), service, ListTreeSizes.Default);
            return candidates.Of(snapshot, snapshot.VisibleRows().Single(row => ReferenceEquals(row.Node, source)));
        }

        // A candidate whose moved row is at the place. The pick reads only the place.
        private static ListTreeCandidate CandidateAt(double y, int depth)
        {
            var scene = CreateScene();
            var candidate = CandidatesOf(scene, FilterOfTheSecondLayer(scene))[0];
            return candidate with { Place = candidate.Place with { Y = y, Depth = depth } };
        }

        // The candidates of one scene, each of its own slot. The pick reads only the place.
        private static IReadOnlyList<ListTreeCandidate> SlotsOfOneScene()
        {
            var scene = CreateScene();
            return CandidatesOf(scene, FilterOfTheSecondLayer(scene));
        }

        private static ListTreeCandidate At(ListTreeCandidate candidate, double y) => candidate with { Place = candidate.Place with { Y = y, Depth = 0 } };

        private static ListTreePress PressAt(double x, double y) => new(new ListTreePoint(x, y), 0, 0);

        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(3, 0, false)]
        [InlineData(4, 0, false)]
        [InlineData(5, 0, true)]
        [InlineData(3, 3, true)]
        [InlineData(0, -5, true)]
        public void PassedThreshold_Moves_TrueOnlyFartherThanTheThreshold(double dx, double dy, bool expected)
        {
            var press = PressAt(10, 10);

            var passed = pick.HasPassedThreshold(press, new ListTreePoint(10 + dx, 10 + dy));

            Assert.Equal(expected, passed);
        }

        [Theory]
        [InlineData(13.9, true)]
        [InlineData(14, false)]
        public void IsNearer_AMoveNearTheDistance_IsTrueOnlyUnderIt(double length, bool expected)
        {
            var keyMove = new ListTreePoint(10, 20);

            var isNearer = ListTreePick.IsNearer(keyMove, new ListTreePoint(10, 20 + length), 14);

            Assert.Equal(expected, isNearer);
        }

        [Fact]
        public void Nearest_ADraggedRowNearAPlace_PicksThatCandidate()
        {
            var scene = CreateScene();
            var candidates = CandidatesOf(scene, scene.Group<EntitiesGroup>(0).Children[1]);
            var first = candidates[0];
            var press = new ListTreePress(new ListTreePoint(100, 400), 10, first.Place.Depth);

            var nearest = pick.Nearest(candidates, press, new ListTreePoint(102, first.Place.Y + 10 + 3));

            Assert.Same(first, nearest);
        }

        [Fact]
        public void Nearest_TwoSlotsAtTheSameY_PicksTheSlotAtTheDepthOfThePointerX()
        {
            var scene = CreateScene();
            var source = FilterOfTheSecondLayer(scene);
            var candidates = CandidatesOf(scene, source);
            var current = Assert.Single(candidates, candidate => ReferenceEquals(candidate.Slot.Target, source));
            var parentEnd = Assert.Single(candidates, candidate => candidate.Place.Y == current.Place.Y && candidate.Place.Depth < current.Place.Depth);
            var press = new ListTreePress(new ListTreePoint(100, current.Place.Y), 0, current.Place.Depth);
            var levelsUp = current.Place.Depth - parentEnd.Place.Depth;

            var atTheStart = pick.Nearest(candidates, press, new ListTreePoint(100, current.Place.Y));
            var toTheLeft = pick.Nearest(candidates, press, new ListTreePoint(100 - levelsUp * 24, current.Place.Y));

            Assert.Same(current, atTheStart);
            Assert.Same(parentEnd, toTheLeft);
        }

        [Fact]
        public void Nearest_APointer24PxToTheRight_PicksTheDeeperOfTwoSlotsAtTheSameY()
        {
            var cardEnd = CandidateAt(70, 3);
            var parentEnd = CandidateAt(70, 2);
            var candidates = new[] { parentEnd, cardEnd };
            var press = new ListTreePress(new ListTreePoint(100, 70), 0, 2);

            var atThePress = pick.Nearest(candidates, press, new ListTreePoint(100, 70));
            var toTheRight = pick.Nearest(candidates, press, new ListTreePoint(124, 70));

            Assert.Same(parentEnd, atThePress);
            Assert.Same(cardEnd, toTheRight);
        }

        [Fact]
        public void Nearest_NoCandidate_ThrowsAnArgumentException()
        {
            var candidates = Array.Empty<ListTreeCandidate>();

            var nearest = () => pick.Nearest(candidates, PressAt(0, 0), new ListTreePoint(0, 10));

            Assert.Throws<ArgumentException>(nearest);
        }

        [Fact]
        public void NearestOrCurrent_ANearestLessThan6PxCloser_KeepsTheCurrent()
        {
            var slots = SlotsOfOneScene();
            var current = At(slots[0], 20);
            var other = At(slots[1], 14.5);

            var picked = pick.NearestOrCurrent(new[] { current, other }, current, PressAt(0, 0), new ListTreePoint(0, 10));

            Assert.Same(current, picked);
        }

        [Fact]
        public void NearestOrCurrent_ANearest6PxCloser_PicksTheNearest()
        {
            var slots = SlotsOfOneScene();
            var current = At(slots[0], 20);
            var other = At(slots[1], 14);

            var picked = pick.NearestOrCurrent(new[] { current, other }, current, PressAt(0, 0), new ListTreePoint(0, 10));

            Assert.Same(other, picked);
        }

        [Fact]
        public void NearestOrCurrent_ACurrentThatIsNotInTheList_PicksTheNearest()
        {
            var slots = SlotsOfOneScene();
            var current = At(slots[0], 10);
            var far = At(slots[1], 40);
            var near = At(slots[2], 12);

            var picked = pick.NearestOrCurrent(new[] { far, near }, current, PressAt(0, 0), new ListTreePoint(0, 10));

            Assert.Same(near, picked);
        }

        [Fact]
        public void NearestOrCurrent_ARebuiltCandidateListLessThan6PxCloser_KeepsTheSlotOfTheCurrent()
        {
            var scene = CreateScene();
            var source = FilterOfTheSecondLayer(scene);
            var current = At(CandidatesOf(scene, source)[0], 20);
            var rebuilt = CandidatesOf(scene, source);
            var kept = At(rebuilt[0], 20);
            var other = At(rebuilt[1], 14.5);

            var picked = pick.NearestOrCurrent(new[] { kept, other }, current, PressAt(0, 0), new ListTreePoint(0, 10));

            Assert.Same(kept, picked);
        }

        private static readonly ListTreePlace RowPlace = new(new ListTreeRowKey(new object(), null), 70, 32, 32, 2, 32, false);

        [Fact]
        public void At_APointerOnARow_KeepsThePointerAndItsOffsetInTheRow()
        {
            var pointer = new ListTreePoint(120, 80);

            var press = ListTreePress.At(pointer, RowPlace);

            Assert.Equal(new ListTreePress(pointer, 10, 2), press);
        }

        [Fact]
        public void AtMiddleOf_ARow_PressesAtTheMiddleOfTheRow()
        {
            var press = ListTreePress.AtMiddleOf(RowPlace, 120);

            Assert.Equal(new ListTreePress(new ListTreePoint(120, 86), 16, 2), press);
        }

        [Fact]
        public void ActionOf_APlainPressOnARow_Selects()
        {
            Assert.Equal(ListTreeRowPressRule.Action.Select, ListTreeRowPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), RowPart.Empty));
        }

        [Fact]
        public void ActionOf_APlainPressOnTheName_Selects()
        {
            Assert.Equal(ListTreeRowPressRule.Action.Select, ListTreeRowPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), RowPart.Name));
        }

        [Fact]
        public void ActionOf_APressOnTheChevronOfACard_PassesOn()
        {
            Assert.Equal(ListTreeRowPressRule.Action.PassOn, ListTreeRowPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), RowPart.Disclosure));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ActionOf_APressOnTheIconOfACard_PassesOn(bool isShiftDown)
        {
            Assert.Equal(ListTreeRowPressRule.Action.PassOn, ListTreeRowPressRule.ActionOf(new(IsControlDown: false, isShiftDown), RowPart.KindIcon));
        }

        [Fact]
        public void ActionOf_ACtrlPressOnTheIconOfACard_Stops()
        {
            Assert.Equal(ListTreeRowPressRule.Action.Stop, ListTreeRowPressRule.ActionOf(new(IsControlDown: true, IsShiftDown: false), RowPart.KindIcon));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ActionOf_ACtrlPressOnARow_AddsOrRemoves(bool isShiftDown)
        {
            Assert.Equal(ListTreeRowPressRule.Action.AddOrRemove, ListTreeRowPressRule.ActionOf(new(IsControlDown: true, isShiftDown), RowPart.Empty));
        }

        [Fact]
        public void ActionOf_AShiftPressOnARow_SelectsARange()
        {
            Assert.Equal(ListTreeRowPressRule.Action.SelectRange, ListTreeRowPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: true), RowPart.Empty));
        }
    }
}
