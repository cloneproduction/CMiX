// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Entries;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move;

// The press on an entry, the rule of a press, the nearest pick and its hysteresis.
public class TreePickTests
{
    private readonly TreePick pick = new(TreeDragNumbers.Default);

    // Layer 1 of A has two entities and a filter. Layer 2 of A has only a modifier, which composition A can also hold.
    private static Scene CreateScene() => Opened(TreeFixtures.CreateScene([2], Fill));

    private static void Fill(Scene scene)
    {
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(0).TextureModifierManager.Edits.AddItem(typeof(Blur));
        scene.LayerOfA(1).ModifierManager.Edits.AddItem(typeof(AlphaModifier));
    }

    private static TreeNode ModifierOfTheSecondLayer(Scene scene) => scene.Rows<ModifiersGroup>(1)[0];

    private static IReadOnlyList<TreeCandidate> CandidatesOf(Scene scene, TreeNode source)
    {
        var service = new TreeDropRules();
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var candidates = new TreeCandidates(new TreeSlots(service), service, TreeSizes.Default);
        return candidates.Of(snapshot, snapshot.VisibleEntries().Single(entry => ReferenceEquals(entry.Node, source)));
    }

    // A candidate whose moved entry is at the place. The pick reads only the place.
    private static TreeCandidate CandidateAt(double y, int depth)
    {
        var scene = CreateScene();
        var candidate = CandidatesOf(scene, ModifierOfTheSecondLayer(scene))[0];
        return candidate with { Place = candidate.Place with { Y = y, Depth = depth } };
    }

    // The candidates of one scene, each of its own slot. The pick reads only the place.
    private static IReadOnlyList<TreeCandidate> SlotsOfOneScene()
    {
        var scene = CreateScene();
        return CandidatesOf(scene, ModifierOfTheSecondLayer(scene));
    }

    private static TreeCandidate At(TreeCandidate candidate, double y) => candidate with { Place = candidate.Place with { Y = y, Depth = 0 } };

    private static TreePress PressAt(double x, double y) => new(new TreePoint(x, y), 0, 0);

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

        var passed = pick.HasPassedThreshold(press, new TreePoint(10 + dx, 10 + dy));

        Assert.Equal(expected, passed);
    }

    [Theory]
    [InlineData(13.9, true)]
    [InlineData(14, false)]
    public void IsNearer_AMoveNearTheDistance_IsTrueOnlyUnderIt(double length, bool expected)
    {
        var keyMove = new TreePoint(10, 20);

        var isNearer = TreePick.IsNearer(keyMove, new TreePoint(10, 20 + length), 14);

        Assert.Equal(expected, isNearer);
    }

    [Fact]
    public void Nearest_ADraggedEntryNearAPlace_PicksThatCandidate()
    {
        var scene = CreateScene();
        var candidates = CandidatesOf(scene, scene.Rows<EntitiesGroup>(0)[1]);
        var first = candidates[0];
        var press = new TreePress(new TreePoint(100, 400), 10, first.Place.Depth);

        var nearest = pick.Nearest(candidates, press, new TreePoint(102, first.Place.Y + 10 + 3));

        Assert.Same(first, nearest);
    }

    [Fact]
    public void Nearest_TwoSlotsAtTheSameY_PicksTheSlotAtTheDepthOfThePointerX()
    {
        var scene = CreateScene();
        // The last layer of A also goes after A, at the root: the same place on the screen, one level up.
        var source = scene.LayerNodeOfA(1);
        var candidates = CandidatesOf(scene, source);
        var current = Assert.Single(candidates, candidate => ReferenceEquals(candidate.Slot.Target, source));
        var parentEnd = Assert.Single(candidates, candidate => candidate.Place.Y == current.Place.Y && candidate.Place.Depth < current.Place.Depth);
        var press = new TreePress(new TreePoint(100, current.Place.Y), 0, current.Place.Depth);
        var levelsUp = current.Place.Depth - parentEnd.Place.Depth;

        var atTheStart = pick.Nearest(candidates, press, new TreePoint(100, current.Place.Y));
        var toTheLeft = pick.Nearest(candidates, press, new TreePoint(100 - levelsUp * 24, current.Place.Y));

        Assert.Same(current, atTheStart);
        Assert.Same(parentEnd, toTheLeft);
    }

    [Fact]
    public void Nearest_APointer24PxToTheRight_PicksTheDeeperOfTwoSlotsAtTheSameY()
    {
        var cardEnd = CandidateAt(70, 3);
        var parentEnd = CandidateAt(70, 2);
        var candidates = new[] { parentEnd, cardEnd };
        var press = new TreePress(new TreePoint(100, 70), 0, 2);

        var atThePress = pick.Nearest(candidates, press, new TreePoint(100, 70));
        var toTheRight = pick.Nearest(candidates, press, new TreePoint(124, 70));

        Assert.Same(parentEnd, atThePress);
        Assert.Same(cardEnd, toTheRight);
    }

    [Fact]
    public void Nearest_NoCandidate_ThrowsAnArgumentException()
    {
        var candidates = Array.Empty<TreeCandidate>();

        var nearest = () => pick.Nearest(candidates, PressAt(0, 0), new TreePoint(0, 10));

        Assert.Throws<ArgumentException>(nearest);
    }

    [Fact]
    public void NearestOrCurrent_ANearestLessThan6PxCloser_KeepsTheCurrent()
    {
        var slots = SlotsOfOneScene();
        var current = At(slots[0], 20);
        var other = At(slots[1], 14.5);

        var picked = pick.NearestOrCurrent([current, other], current, PressAt(0, 0), new TreePoint(0, 10));

        Assert.Same(current, picked);
    }

    [Fact]
    public void NearestOrCurrent_ANearest6PxCloser_PicksTheNearest()
    {
        var slots = SlotsOfOneScene();
        var current = At(slots[0], 20);
        var other = At(slots[1], 14);

        var picked = pick.NearestOrCurrent([current, other], current, PressAt(0, 0), new TreePoint(0, 10));

        Assert.Same(other, picked);
    }

    [Fact]
    public void NearestOrCurrent_ACurrentThatIsNotInTheList_PicksTheNearest()
    {
        var slots = SlotsOfOneScene();
        var current = At(slots[0], 10);
        var far = At(slots[1], 40);
        var near = At(slots[2], 12);

        var picked = pick.NearestOrCurrent([far, near], current, PressAt(0, 0), new TreePoint(0, 10));

        Assert.Same(near, picked);
    }

    [Fact]
    public void NearestOrCurrent_ARebuiltCandidateListLessThan6PxCloser_KeepsTheSlotOfTheCurrent()
    {
        var scene = CreateScene();
        var source = ModifierOfTheSecondLayer(scene);
        var current = At(CandidatesOf(scene, source)[0], 20);
        var rebuilt = CandidatesOf(scene, source);
        var kept = At(rebuilt[0], 20);
        var other = At(rebuilt[1], 14.5);

        var picked = pick.NearestOrCurrent([kept, other], current, PressAt(0, 0), new TreePoint(0, 10));

        Assert.Same(kept, picked);
    }

    private static readonly TreePlace EntryPlace = new(new TreeEntryKey(new object(), null, null), 70, 32, 32, 2, 32, false);

    [Fact]
    public void At_APointerOnAnEntry_KeepsThePointerAndItsOffsetInTheEntry()
    {
        var pointer = new TreePoint(120, 80);

        var press = TreePress.At(pointer, EntryPlace);

        Assert.Equal(new TreePress(pointer, 10, 2), press);
    }

    [Fact]
    public void AtMiddleOf_AnEntry_PressesAtTheMiddleOfTheEntry()
    {
        var press = TreePress.AtMiddleOf(EntryPlace, 120);

        Assert.Equal(new TreePress(new TreePoint(120, 86), 16, 2), press);
    }

    [Fact]
    public void ActionOf_APlainPressOnAnEntry_Selects()
    {
        Assert.Equal(TreeEntryPressAction.Select, TreeEntryPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), EntryPart.Empty));
    }

    [Fact]
    public void ActionOf_APlainPressOnTheName_Selects()
    {
        Assert.Equal(TreeEntryPressAction.Select, TreeEntryPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), EntryPart.Name));
    }

    [Fact]
    public void ActionOf_APressOnTheChevronOfACard_PassesOn()
    {
        Assert.Equal(TreeEntryPressAction.PassOn, TreeEntryPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: false), EntryPart.Disclosure));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActionOf_APressOnTheIconOfACard_PassesOn(bool isShiftDown)
    {
        Assert.Equal(TreeEntryPressAction.PassOn, TreeEntryPressRule.ActionOf(new(IsControlDown: false, isShiftDown), EntryPart.KindIcon));
    }

    [Fact]
    public void ActionOf_ACtrlPressOnTheIconOfACard_Stops()
    {
        Assert.Equal(TreeEntryPressAction.Stop, TreeEntryPressRule.ActionOf(new(IsControlDown: true, IsShiftDown: false), EntryPart.KindIcon));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActionOf_ACtrlPressOnAnEntry_AddsOrRemoves(bool isShiftDown)
    {
        Assert.Equal(TreeEntryPressAction.AddOrRemove, TreeEntryPressRule.ActionOf(new(IsControlDown: true, isShiftDown), EntryPart.Empty));
    }

    [Fact]
    public void ActionOf_AShiftPressOnAnEntry_SelectsARange()
    {
        Assert.Equal(TreeEntryPressAction.SelectRange, TreeEntryPressRule.ActionOf(new(IsControlDown: false, IsShiftDown: true), EntryPart.Empty));
    }
}
