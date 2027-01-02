# Plan 2: The fixes after the speed audit of the Studio

## Purpose

An operator at Dataland prepares a show in the Studio and changes it during the show: they drag an entity to a layer, undo, click a
layer, open a tab, open a project. A drop must never lose an item, also when the project changes under the drag. The four slowest
actions of the audit must answer at once in a large project, because the operator works while the wall plays.

Scope: the Studio (CMiX.Studio.Avalonia, CMiX.UI) and two classes of CMiX.Core (`VisibilityProcessor`, `ProjectSyncTarget`). No change
of the wire, of a project file or of a name that a VL patch uses. `SyncProtocol.Version` stays.

Status: done on 2026-12-30. 1.1 `eef658bcc`, 1.2 `56940c14f`, 1.3 `4f7381083` and `d7c9354b5`, 1.4 `dcca68b4a`, 2.1 `bc00647e0`,
2.2 `aed4b3d19`, `3762e550a` and `418546a2d`, 2.3 `216105690` and `55becb7d4`, 2.4 `9ec3862d7` and `9fd91115d`.

| Large project, median in ms | Before | After |
|---|---|---|
| Undo the drop of 20 layers | 1773 | 83 |
| Group 20 layers, then undo it | 254, 730 | 101, 212 and the bodies in 240 |
| Open 500 layers on top of 500 | 2991 | 1085 |
| Load from the engine, the whole time | 1141 | 924 |
| Show the panel Tabs in an area | 903 | 28 |
| Show the tab Textures the first time | 465 | 55 |
| Show the tab Entities again | 185 | 14 |
| Click a layer | 354 | 60 and the bodies in 277 |
| Duplicate a layer | 327 | 65 and the bodies in 236 |

The mixed load passes. The suites of Core, UI and Studio pass, but for one test of the Network panel (task `2b2n`).
Not proven: an engine in vvvv with step 2.2.

## What is proven, and how

All probes ran in the scratch copy `D:\scratch\CMiX\51603c-fixes`, in Release, with no window, on a computer that was not quiet.
A time is a comparison between two runs of the same probe, not a result.

| Claim | Proof |
|---|---|
| Error (a) needs no second Studio | A probe test: one Studio, a mouse drag of an entity to a new layer, Ctrl+Z two times during the drag, then the release. The layer leaves the project. The drag keeps it as its place. The tree still shows one entry of a removed item. After the drop the entity is in no layer of the project. One undo brings it back, and the redo steps are lost |
| The undo key works during a drag | The same probe: `UndoCommand` of `Main` has no check of `IsDragging`. Every key of the tree has one |
| The cause of (a) | `TreeDragSession.Begin` reads `Entries.ShownSnapshot()` one time. Only `SetOpen` makes the places again. `TreeDrop.Move` does not check that its source and its target are in the tree |
| Error (b) comes only from two adds to one list in the same frame | The mixed load ran two times. As it is: 96 errors of the order. With the add of the other Studio one frame earlier: 0. The five errors of (a) are the same in both runs |
| The cause of (b) | A Studio applies its own edit at once and skips its own entries of the stream (`MessageApplier.IsOwn`). The list messages hold an index (`MessageAddItem`, `MessageMoveItem`). The Redis script refuses a write only when the writer is behind the stream, not when another writer added an entry |
| The tree scrolls 20 times for 20 selections | A probe counts the `RequestBringIntoView` events of the tree for 20 selections by the program: 20, in 183 to 265 ms. With the fix: 1, in 43 to 65 ms. The scroll offset at the end is the same. Two calls each |
| The visible items are listed again for each item | A counter in `VisibilityProcessor.Refresh`: 2204 refreshes for one load of the large project, and 2204 for one clear. With the fix: 1 and 1. Load 445 to 520 ms, then 256 to 261. Clear 164 to 171 ms, then 37 to 50. The visible ids are the same |
| An error in a load does not keep the visibility held | A probe throws inside a hold, two times. After each throw the next change raises `Changed` |
| A list with a `VirtualizingStackPanel` keeps its sizes | The tab Entities with 400 items: 400 entries built, then 6. The height of the list (154), the extent (10398), the height of an entry (24) and the step from entry to entry (26) are the same |
| The keys of a list | Today the list does not follow the keys: 30 times Down selects entry 30, and the scroll offset stays 0. With the fix the selected entry is in view after Down, End and Home |
| An invisible control builds nothing | Avalonia calls `ApplyTemplate` only for a visible control (`Layoutable.MeasureCore`). The probe: 5 cards, first frame 320 to 484 ms, then 85 to 101 ms with invisible bodies. The bodies then take 273 to 364 ms |
| Input and a frame come between two bodies | A probe posts a Background job that posts an Input job and a Render job, then a second Background job. The order is: first job, Render, Input, second job |
| Late bodies lose the scroll place of the inspector | A probe scrolls the inspector to 600 and shows another layer. Today the offset stays 600. With late bodies it goes to 0. With the kept height of step 2.4 it stays 600 |
| A change of the inspected item while bodies wait | A probe shows a layer, runs only the jobs down to Input, shows another layer: the 3 waiting bodies of the first layer never show, the 5 bodies of the new layer show. A layer that leaves the project while its bodies wait gives no error |
| The fix of (a) works | A trial of steps 1.1 to 1.3 in the scratch copy: the probe test of the undo key passes, the entity stays in the project, and the tree shows no entry of a removed item. 1461 tests of the tree pass with the trial. In the mixed load the five errors of (a) are gone |
| The tests that exist accept the speed fixes | With each fix in place: 90 of 90 tests of the tree (step 2.1), 145 of CMiX.Core and 88 of the Studio (step 2.2), 75 of CMiX.UI and 141 of 142 of the Studio (step 2.3), 748 of 748 of the inspector and its views (step 2.4) |

## The order

Phase 1 comes first: it is the only phase that can lose data. The four steps of phase 2 do not depend on each other.
The owner knows the order inspector, tree, lists, visibility. This plan advises another order for phase 2: tree, visibility, lists,
inspector. The tree fix is one line with the largest gain. The inspector fix is the only one with a new control, a name to decide and a
risk for the scroll place. See question 1.

| Step | What | Complexity |
|---|---|---|
| 1.1 | A drop refuses an item that left the project | 2 |
| 1.2 | The drag follows the tree | 4 |
| 1.3 | The context menu of a removed item closes | 2 |
| 1.4 | Two Studios: the limit is written, and the measure respects it | 2 |
| 2.1 | The tree scrolls one time after a change of the selection | 2 |
| 2.2 | The visible items are listed one time per load or clear | 3 |
| 2.3 | The lists of the tabs build only the entries in view | 3 |
| 2.4 | The inspector shows the layer first, then the bodies of its cards | 4 |

Each step is one commit. The build and the tier 1 tests pass at each commit. Every step also runs the rule tests of tier 1:
SizeLiteralTests, ColorLiteralTests, CaptionBindingTests, TestNameTests, XmlnsPrefixTests and StaticStateTests, and FolderTests and
OneTypePerFileTests for a new file.

## Phase 1. The two errors

### Error (a): a real error

An item leaves the project during a drag. The cause can be the undo key, a Load from engine, or a message of another peer.
Blender has no such case: a drag is modal there, the keys go to the drag, and no other user changes the scene. CMiX has peers and an
undo key that works during a drag, so the drag must accept that the tree changes.

```
BEFORE                                   AFTER
┌──────────────────────────┐             ┌──────────────────────────┐
│ Drag of "Entity 1"       │             │ Drag of "Entity 1"       │
│ place: inside "Layer 4"  │             │ place: inside "Layer 4"  │
└────────────┬─────────────┘             └────────────┬─────────────┘
             ▼                                        ▼
┌──────────────────────────┐             ┌──────────────────────────┐
│ Ctrl+Z removes "Layer 4" │             │ Ctrl+Z removes "Layer 4" │
└────────────┬─────────────┘             └────────────┬─────────────┘
             ▼                                        ▼
┌──────────────────────────┐             ┌──────────────────────────┐
│ The tree still shows     │             │ The tree shows 3 layers  │
│ "Layer 4" as the place   │             │ The place is the nearest │
└────────────┬─────────────┘             │ one that exists          │
             ▼                           └────────────┬─────────────┘
┌──────────────────────────┐                          ▼
│ Drop: "Entity 1" goes to │             ┌──────────────────────────┐
│ the removed "Layer 4"    │             │ Drop: "Entity 1" is in a │
│ It is in no layer        │             │ layer of the project     │
└──────────────────────────┘             └──────────────────────────┘
```

### Step 1.1. A drop refuses an item that left the project (complexity 2)

The user sees: nothing moves, and the Log says why. Before this step the entity leaves the project.

```csharp
// TreeDrop, before
public DropMove Move(TreeNode root, TreeNode source, TreeNode target, DropPosition position)
{
    var owner = position == DropPosition.Inside ? target : target.Parent;

// TreeDrop, after
public DropMove Move(TreeNode root, TreeNode source, TreeNode target, DropPosition position)
{
    if (!TreeWalk.IsInTree(source) || !TreeWalk.IsInTree(target))
        return new DropMove(DropOutcome.None with { Reason = UiText.Of("The place is no longer in the project") }, null);

    var owner = position == DropPosition.Inside ? target : target.Parent;
```

```csharp
// TreeWalk, new, beside NearestInTree
public static bool IsInTree(TreeNode node) => ReferenceEquals(NearestInTree(node), node);
```

- Why here: `Move` is the one door of every drop: the mouse, the keys of the grab and a block (`MoveBlock` calls it for each entry).
  `LogBlock` already writes `outcome.Reason` to the Log as a warning.
- The next call: a refused drop changes nothing, so the next drop to a place that exists moves the item. The test drops two times.
- Files: `Tree/Drop/TreeDrop.cs`, `Tree/Nodes/TreeWalk.cs`, the text files of Chinese and Turkish, `Tree/Drop/TreeDropTests` (new
  class, next to `TreeDropRulesTests`), `Tree/Nodes/TreeWalkTests` (new class).
- Names: `TreeWalk.IsInTree` is new, in the family of `NearestInTree`. The text is new: question 4.
- Tests: `Move_ATargetThatLeftTheProject_MovesNothingAndTheNextMoveWorks`, `Move_ASourceThatLeftTheProject_MovesNothing`,
  `IsInTree_ANodeUnderARemovedParent_IsFalse`. Tier 1: TreeDrop, TreeWalk, TreeDropRules, TreeDropText, MoveBlocked,
  ProjectTreeSelectionAfterDrop, TextInCodeTests, StaleWordTests.
- Measure: the mixed load (`MixedLoadMeasureTests`): "The entity is lost after the drop" 1, then 0.
- The owner checks: drag an entity to a layer that was added last, and hold it. Press Ctrl+Z until the layer leaves. Release. The
  entity is where it was, and the Log has one warning.
- Risk, checked: a trial of this guard together with step 1.2 ran in the scratch copy. The probe test of the undo key passes with
  it: the entity stays in the project. 1461 tests of the tree pass (the views of the tree, the drag, the drop, the project tree).
  The guard alone did not run.

### Step 1.2. The drag follows the tree (complexity 4)

The user sees: when an item leaves or enters the project during a drag, the tree shows the new project at once. The drag offers only
places that exist. When the dragged item itself left, the drag ends and nothing moves.

```csharp
// PanelTreeEntries, before
private void Rebuild()
{
    var roots = Roots ?? [];
    watch.Watch(roots);
    shown.Arrange(roots, Sizes, ShownFilter);
    InvalidateMeasure();
}

// PanelTreeEntries, after
// Raised after the entries follow a change of the tree.
public event EventHandler? Rebuilt;

private void Rebuild()
{
    var roots = Roots ?? [];
    watch.Watch(roots);
    shown.Arrange(roots, Sizes, ShownFilter);
    InvalidateMeasure();
    Rebuilt?.Invoke(this, EventArgs.Empty);
}
```

```csharp
// TreeDragSession, before: only a card that the drag opens makes the places again
private void SetOpen(TreeNode card, bool isOpen)
{
    if (drag is not { } running || tree is null)
        return;

    card.IsExpanded = isOpen;
    Entries.ApplyTreeChanges();
    running.MakeCandidates(Entries.ShownSnapshot());
    ShowAgain(running);
}

// TreeDragSession, after: each rebuild of the entries makes the places again
private void SetOpen(TreeNode card, bool isOpen)
{
    if (drag is null || tree is null)
        return;

    card.IsExpanded = isOpen;
    Entries.ApplyTreeChanges();
}

private void OnEntriesRebuilt(object? sender, EventArgs e)
{
    if (drag is not { } running)
        return;

    if (running.Nodes.Nodes.Any(node => !TreeWalk.IsInTree(node)))
    {
        Cancel();
        return;
    }

    running.MakeCandidates(Entries.ShownSnapshot());
    ShowAgain(running);
}
```

```csharp
// TreeDragSession.Drop, before
if (!HasDropPlace || drag is not { Look: { } look } ended || tree is not { } project)
    return;

// TreeDragSession.Drop, after: a rebuild that still waits runs before the drop reads its place
Entries.ApplyTreeChanges();
if (!HasDropPlace || drag is not { Look: { } look } ended || tree is not { } project)
    return;
```

- The session subscribes to `Entries.Rebuilt` in `OnWatch` and ends it in `OnUnwatch`, as it does for `Rest.Rested`.
- The next tick: each later rebuild runs the same handler. The test removes two items, one after the other, during one drag, and
  checks the places after each. A second test ends a drag by the removal of its item, then starts a new drag and drops.
- Files: `Views/Tree/PanelTreeEntries.cs`, `Views/Tree/Input/Drag/TreeDragSession.cs`, `TreeEntryDragTests`, `TreeBlockDragTests`,
  `Performance/MixedLoadMeasureTests.cs` (the script of the drag scene, see below).
- Names: `Rebuilt` is new. The candidates are `Rebuilt` (the method is `Rebuild`, the queue is `TreeRebuildQueue`),
  `TreeChangesApplied` (the method `ApplyTreeChanges`) and `Arranged`. Advice: `Rebuilt`. `OnEntriesRebuilt` is new. `SetOpen` keeps
  its name and loses two lines.
- Tests: `Track_AnItemRemovedDuringTheDrag_ShowsNoEntryOfItAndOffersNoPlaceAtIt` (two removals),
  `Drop_TheLayerOfTheDropRemovedDuringTheDrag_KeepsTheEntity`, `Track_TheDraggedItemRemoved_EndsTheDragAndTheNextDragWorks`,
  `Drop_AfterTheUndoKeyDuringTheDrag_KeepsTheEntity` (the probe test of this plan, with the real key). Tier 1: TreeEntryDrag,
  TreeBlockDrag, TreeEntryDragOpen, TreeEntryDragDrop, TreeGrab, TreeDrag, TreeDragState, TreeBrightEntries, TreeAutoScroll,
  PanelTreeEntries, PanelProjectTree.
- Measure: the mixed load: "The tree shows a removed item during the drag" 25, "The drag still holds a removed item" 12, "The drag
  still offers a place at a removed item" 1: all 0 after the step. `TreeDragMeasureTests`, "Move ... to the next place", gives the
  time of one move before and after: it must not grow, because the handler runs only when the tree changes.
- The owner checks: (1) drag an entity, hold it, press Ctrl+Z so that a layer leaves: the layer leaves the tree during the drag.
  (2) Release: the entity lands at the place that the tree shows. (3) Drag a layer and press Ctrl+Z until that layer leaves: the
  drag ends. (4) A drag over a closed card still opens it after the rest time. (5) The grab with the keys still moves an entry.
- Risks, checked by the trial: the probe test passes, and the tree shows no entry of a removed item. 1461 tests of the tree pass,
  so the card that a drag opens, the grab with the keys, the drag of a block, the automatic scroll and the toggles of the view
  keep their behavior. In the trial `SetOpen` still made the places itself: the step removes its two lines, and
  `TreeEntryDragOpenTests` is in its tier 1.
- The mixed load with the trial: the five errors of (a) are gone. The scene "Drag an entity while another Studio removes" then
  stops in another way, because its script expects the old behavior: it reads the landing place one time at the start
  (`Assert.Equal(landing, drag.Picked)`), and it moves a drag that has ended when the dragged item or its layer left. The step
  changes the script: it reads the landing place after the last change of the tree, and it expects the end of the drag in the two
  cycles that remove the dragged item. So `MixedLoadMeasureTests.cs` is a file of this step.

### Step 1.3. The context menu of a removed item closes (complexity 2)

The user sees: a context menu that is open on a layer closes when that layer leaves the project.

```csharp
// TreeMenus.PrepareMenu, before
Host.ContextMenu = menu;

// TreeMenus.PrepareMenu, after
Host.ContextMenu = menu;
menuNode = entry?.DataContext as TreeNode;
```

```csharp
// TreeMenus, new. It subscribes to Entries.Rebuilt in OnWatch and ends it in OnUnwatch.
private void OnEntriesRebuilt(object? sender, EventArgs e)
{
    if (menuNode is { } node && Host.ContextMenu is { IsOpen: true } menu && !TreeWalk.IsInTree(node))
        menu.Close();
}
```

- The Add menu already does this for its target (`TreeWalk.NearestInTree(addTarget)`), so it is not in this step.
- The next call: the menu of the next right click is a new menu with a new node. The test opens and removes two times.
- Files: `Views/Tree/Input/TreeMenus.cs`, `TreeMenusTests`.
- Names: `menuNode` is new, beside `addTarget`.
- Tests: `Rebuild_TheItemOfTheOpenMenuRemoved_ClosesTheMenu` (two times), `Rebuild_AnotherItemRemoved_KeepsTheMenuOpen`.
  Tier 1: TreeMenus, PopupWiringGuardTests, PressReleaseTests.
- Measure: the mixed load: "The context menu of a removed layer is still open" 1, then 0.
- The owner checks: open the context menu of the layer that was added last, press Ctrl+Z: the menu closes. The menu of another
  layer stays open.
- Risk, checked by the trial: the 1461 tests of the tree pass with the close in place, `TreeMenusTests` among them. In the mixed
  load with the trial the error of the open menu is gone. Its scene "Open popups and sections" then reports two other errors
  ("Cycle 0 ended at once" at the open of the preset list, and a project that is not as at the start). They come after the stopped
  cycles of the drag scene. Whether they stay when that script is right is not proven: the step runs the mixed load and decides.

### Error (b): a limit by design, not an error of the Studio and not only an artefact

`docs/sync.md` says: "There is one writer. Only the Studio appends to the stream". The sync has no rule for two writers. The measure
starts a second Studio on the same show and lets both add a layer to one composition in the same frame.

```
┌──────────────────────────────┐   ┌──────────────────────────────┐
│ Studio 1 adds "Mine" at 1    │   │ Studio 2 adds "Theirs" at 3  │
│ and shows it at once         │   │ and shows it at once         │
└──────────────┬───────────────┘   └──────────────┬───────────────┘
               ▼                                  ▼
┌─────────────────────────────────────────────────────────────────┐
│ The stream: "Mine" at 1, then "Theirs" at 3                     │
└──────────────┬──────────────────────────────────┬───────────────┘
               ▼                                  ▼
┌──────────────────────────────┐   ┌──────────────────────────────┐
│ Studio 2 and every engine:   │   │ Studio 1 applied "Theirs"    │
│ A, Mine, B, Theirs, C        │   │ before its own entry came:   │
│                              │   │ A, Mine, B, C, Theirs        │
└──────────────────────────────┘   └──────────────────────────────┘
```

- What is real: a second Studio on one show can leave the first Studio with another order than the engines, while it shows
  "In sync". Today the only sign is one warning in the Log: "Another Studio is on this show".
- What is an artefact: the 96 errors. Each comes from the same case, two adds in one frame. An operator cannot do that 96 times.
- What it is not: an error of one Studio. With one Studio and its engines the order cannot differ, because one peer writes.

### Step 1.4. Two Studios: the limit is written, and the measure respects it (complexity 2)

The user sees: nothing in the Studio. The document says the limit, and the mixed load can pass.

```markdown
<!-- docs/sync.md, before -->
There is one writer. Only the Studio appends to the stream and writes the
snapshot. Engines read and apply. An engine never appends and never pushes.

<!-- docs/sync.md, after: one paragraph more -->
Two Studios on one show are not supported. When both change the same list at the same moment, a Studio can keep another order
than the engines, and it still shows "In sync". A Studio writes a warning to the Log when it sees another Studio on its show.
```

```csharp
// MixedLoadMeasureTests, scene 1, before: the other Studio adds its layer in the frame of the own add
if (step == 1)
    load.OtherStudio("another Studio adds a layer", () => theirs = other.AddLayer(composition, 3));

// after: one frame earlier, so the own add comes after the entry of the other Studio
if (step == 0)
    load.OtherStudio("another Studio adds a layer", () => theirs = other.AddLayer(composition, 3));
```

- Files: `docs/sync.md`, `CMiX.Studio.Avalonia.Tests/Performance/MixedLoadMeasureTests.cs`.
- Names: none.
- Tests: none for the document. The measure itself is the check: `CMIX_MEASURE` set, filter `MixedLoadMeasureTests`.
- Measure: the mixed load: "The two Studios have other layers, or another order of the layers" 96, then 0 (proven by the probe).
  After steps 1.1 to 1.4 the mixed load must find no error. The trial did not reach this: see "Not proven".
- The owner checks: the new paragraph of `docs/sync.md`.
- Risk, checked: the removals by the other Studio stay in the measure. They are the same change as an undo or a Load from engine,
  so they still test steps 1.1 to 1.3.
- A stronger sign for the operator (the Network panel shows the other Studio, or the Studio shows "Not in sync") is question 2.

## Phase 2. The four speed fixes

### Step 2.1. The tree scrolls one time after a change of the selection (complexity 2)

The user sees: the undo of a drop of 20 layers, a group of 20 layers and its undo answer faster. The tree shows the last selected
entry, as today.

```csharp
// TreeEntryReveal, before
Context.Lifetime.Post(() => RevealEntry(node), DispatcherPriority.Loaded);

// TreeEntryReveal, after
Context.Lifetime.Post(() => RevealSelected(node), DispatcherPriority.Loaded);

// Only the entry that is still selected comes into view.
private void RevealSelected(TreeNode node)
{
    if (ReferenceEquals(tree?.SelectedNode, node))
        RevealEntry(node);
}
```

- Why not one flag "a reveal is posted": `Lifetime.Post` drops its job when the view leaves the window. A flag would then stay set,
  and the tree would never scroll again. The check of the node has no state.
- The next call: each selection posts its own job, so the next selection scrolls again. The test selects 20 entries two times.
- Files: `Views/Tree/Input/Scroll/TreeEntryReveal.cs`, `Views/Tree/Input/Scroll/TreeEntryRevealTests.cs` (new).
- Names: `RevealSelected` is new, in the family `RevealEntry`, `RevealPlace`, `RevealAddLine`.
- Tests: `Select_TwentyEntriesByTheProgram_BringsOnlyTheLastOneIntoView` (two times, it counts the `RequestBringIntoView` events
  and checks that the last entry is in view), `Select_OneEntryByTheProgram_BringsItIntoView`. Tier 1: TreeEntryReveal,
  TreeAutoScroll, TreeScrollAnchor, ProjectTreeSelectionAfterDrop, FolderTests, OneTypePerFileTests.
- Measure: `TreeDragMeasureTests`, "Undo the drop of 20 layers" (1823 ms in the audit, 238 in the trial), and
  `TreeGroupMeasureTests`, the group of 20 layers and its undo (249 and 701 in the audit, 96 and 550 in the trial).
- The owner checks: (1) select 20 layers, drop them at the end of the tree, press Ctrl+Z: the tree shows the layers at their old
  place. (2) Group 20 layers: the new group is in view. (3) A click in the preview on an entity still brings its entry into view.
- Risk, checked: 90 tests of the tree that exist (the scroll, the drag, the selection, the undo) pass with the fix. The scroll
  offset at the end is the one of today (probe). A selection that is replaced before its job runs does not scroll: this is the
  purpose.

### Step 2.2. The visible items are listed one time per load or clear (complexity 3)

The user sees: a project opens faster, also on top of an open project, and a Load from engine stops the Studio for a shorter time.

```csharp
// VisibilityProcessor, before
private void Refresh()
{
    UpdateMutedBySolo();
    VisibleIds = prefabs.Keys.Where(id => !IsHidden(id)).ToArray();
    Changed?.Invoke();
}

// VisibilityProcessor, after
// Holds the refresh until the last hold ends, then refreshes one time.
public IDisposable Hold()
{
    holds++;
    return new HoldScope(this);
}

private void Release()
{
    holds--;
    if (holds > 0 || !isStale)
        return;

    isStale = false;
    Refresh();
}

private void Refresh()
{
    if (holds > 0)
    {
        isStale = true;
        return;
    }

    UpdateMutedBySolo();
    VisibleIds = prefabs.Keys.Where(id => !IsHidden(id)).ToArray();
    Changed?.Invoke();
}
```

```csharp
// ProjectSyncTarget.ApplySnapshot, before          // after
using (_origins.Enter(ChangeOrigin.Load))           using (_origins.Enter(ChangeOrigin.Load))
{                                                   using (_visibility.Hold())
    _project.ApplySnapshot((ProjectModel)model);    {
                                                        _project.ApplySnapshot((ProjectModel)model);

// ProjectSession.ClearAll, before                  // after
using (_transactions.Begin())                       using (_visibility.Hold())
{                                                   using (_transactions.Begin())
                                                    {

// ProjectSession.LoadProject, before               // after
using (_origins.Enter(ChangeOrigin.Load))           using (_origins.Enter(ChangeOrigin.Load))
{                                                   using (_visibility.Hold())
    ClearAll();                                     {
                                                        ClearAll();
```

- The pattern is the one of `ControlMessenger.Hold()`: a counter, and a private `HoldScope` that releases one time. The trial of
  the audit reached the processor through a static field. This plan injects `VisibilityProcessor` into `ProjectSyncTarget` and
  `ProjectSession`: both come from the container, so no caller changes.
- A failure: `using` ends the hold when the load throws. `LoadProject` then calls `ClearAll` in its `catch`, inside the same hold,
  and the one refresh comes at the end. The next change after the failure refreshes at once. The test throws two times.
- During a hold, `IsHidden` still reads the live `Hidden` of each item. Only the solo mute and `VisibleIds` wait. Each reader gets
  `Changed` at the end of the hold, as after each item today.
- Files: `CMiX.Core/Engine/VisibilityProcessor.cs`, `CMiX.Core/Networking/ProjectSyncTarget.cs`,
  `CMiX.Studio.Avalonia/Shell/Persistence/ProjectSession.cs`, `VisibilityProcessorTests`, `ProjectSessionTests`,
  `ProjectSyncTargetTests`.
- Names: `Hold` is new on `VisibilityProcessor`, the same word as `ControlMessenger.Hold`. `VisibleIds`, `Changed`, `IsHidden` and
  `IsMutedBySolo` keep their names: a VL patch reads `VisibleIds`.
- Tests: `Hold_ManyItemsAdded_RaisesChangedOneTimeAtTheEnd`, `Hold_NoChange_RaisesNothing`, `Hold_InAHold_RefreshesAfterTheLastOne`,
  `Hold_AnErrorInTheHold_TheNextChangeRefreshes` (two times), `LoadProject_ALargeProject_RefreshesTheVisibilityOneTime`,
  `LoadProject_AFailedApply_LeavesNoHold` (two times), `ApplySnapshot_AProject_RefreshesTheVisibilityOneTime`. Tier 1:
  VisibilityProcessor, VisibleItemsProcessor, UpdateOrderProcessor, RenderStepProcessor, RenderListProcessor, TextureListProcessor,
  ProjectSyncTarget, ProjectSession, PreviewSources.
- Measure: `ProjectMeasureTests`, the open of 500 layers on top of 500 (2728 ms in the audit, 1022 in the trial), and
  `ProjectPullMeasureTests`, the longest stop of a Load from engine (702, then 541).
- The owner checks: (1) open a large project on top of another: it is faster. (2) A hidden layer and a soloed layer of the file
  show their state in the tree and in the preview after the open. (3) New project: the tree and the preview are empty.
- Risks, checked: 145 tests of CMiX.Core (the processors, the project, the sync target) and 88 tests of the Studio (the session,
  the persistence, the preview sources) pass with the hold in place. An error inside a hold leaves no hold (probe, two times).
- Not proven: an engine. `ProjectSyncTarget` also runs in the engine, so an engine gets the same hold when it applies a snapshot.
  The readers of the engine go through `VisibleItemsProcessor`, which reads the live lists and filters an id with no control. No
  test of this plan runs an engine in vvvv. The owner loads a project from the Studio and looks at the wall one time.

### Step 2.3. The lists of the tabs build only the entries in view (complexity 3)

The user sees: the tabs Entities, Textures, Cameras and Lights of the right area show at once in a large project. The list of a
slot (the textures of an entity) too. With the keys, the list now follows the selected entry.

The trial of the audit put a `VirtualizingStackPanel` in all three themes of `ListBox.axaml`. This plan changes only `ListBoxCMiX`:

| List | Panel today | After | Why |
|---|---|---|---|
| `ListBoxCMiX` in `ListBoxRepository` (the four tabs) | `ItemsPanelEntries` | Only the entries in view | It has its own scroll viewer and entries of one height. 400 entities, 200 textures |
| `ListBoxCMiX` in `ListPrefabSlot` | `ItemsPanelEntries` | Only the entries in view | The same control |
| `ListBoxCMiX` in `PanelNetwork` (the engines) | Its own `VirtualizingStackPanel` | The one of the theme | The copy in the panel goes |
| `ListBox` (plain theme) | `ItemsPanelEntries` | No change | No measure shows a slow one. The font list has its own measure |
| `ListBoxEditableList` | `ItemsPanelEntries` | No change | No scroll viewer: it is as high as its items, and it reorders by a drag over every entry |
| `ComboBox`, `ComboBoxPath`, `ListPicker`, `ContextMenu`, `Menu` | `ItemsPanelEntries` | No change | A popup sizes to its entries |

```xml
<!-- Themes/Templates/ItemsPanelEntries.axaml, new, beside ItemsPanelEntries -->
<!-- The panel of a list with its own scroll viewer: it builds only the entries in view. An entry has half of SpacingItem above and below it. -->
<ItemsPanelTemplate x:Key="ItemsPanelEntriesInView">
    <VirtualizingStackPanel CacheLength="0.1" Margin="{DynamicResource MarginGapHalfOut}" />
</ItemsPanelTemplate>
```

```xml
<!-- ListBox.axaml, the theme of ListBoxCMiX, before -->
<Setter Property="ItemsPanel" Value="{StaticResource ItemsPanelEntries}" />

<!-- after -->
<Setter Property="ItemsPanel" Value="{StaticResource ItemsPanelEntriesInView}" />
```

```xml
<!-- PanelNetwork.axaml, before: its own panel and its own style of the entry. After: both go, the theme gives them. -->
<ui:ListBoxCMiX.ItemsPanel>
    <ItemsPanelTemplate>
        <VirtualizingStackPanel CacheLength="0.1" Margin="{DynamicResource MarginGapHalfOut}" />
    </ItemsPanelTemplate>
</ui:ListBoxCMiX.ItemsPanel>
<ui:ListBoxCMiX.Styles>
    <Style Selector="ListBoxItem">
        <Setter Property="Margin" Value="{Binding Source={StaticResource MarginGapHalfOut}, Converter={x:Static ui:ThicknessConverters.Outward}}" />
    </Style>
</ui:ListBoxCMiX.Styles>
```

- A `VirtualizingStackPanel` of Avalonia 11.3 has no `Spacing`. So the gap is half above and half below each entry, as
  `PanelNetwork` does today (`bc547830c`). The style of the entry moves from `PanelNetwork` to `ListBoxCMiX`. The probe gave it
  from the code of the control, and the sizes are equal. The step gives it in the theme when `ListBoxCMiXTests` measures the same
  sizes, else in the control.
- `ScrollStep` already moves the wheel by one line in such a list (`264fe912d`).
- Files: `CMiX.UI/Themes/Templates/ItemsPanelEntries.axaml`, `CMiX.UI/Themes/ControlThemes/ListBox.axaml`,
  `CMiX.UI/Controls/Collection/ListBoxCMiX.cs` (only when the style is in the control),
  `CMiX.Studio.Avalonia/Views/Shell/Networking/PanelNetwork.axaml`, `docs/ui-library.md` (the sentence about `PanelNetwork`),
  `ListBoxCMiXTests`, `ListBoxRepositoryTests`.
- Names: `ItemsPanelEntriesInView` is new: question 3. `ItemsPanelEntries` keeps its name and its users.
- Tests: `Show_ManyItems_BuildsOnlyTheEntriesInView`, `Show_ManyItems_HasTheSizesOfAListThatBuildsEveryEntry` (the height, the
  extent and the step from entry to entry, against a list with `ItemsPanelEntries`), `KeyDown_ThirtyTimes_KeepsTheSelectedEntryInView`
  (two times: down, then up), `KeyEnd_ALongList_ShowsTheLastEntry`. Tier 1: ListBoxCMiX, ListBoxRepository, EntryIcon, EntryNumber,
  ScrollStep, ListPrefabSlot, TabRepository, PanelMainTabs, PanelNetwork, EngineList, GapRuleTests, StackGapTests,
  StitchedSettingsTests, PanelInspectorInsetTests, StyleCopyTests.
- Measure: `MainTabsMeasureTests` (the tab Textures the first time, 460 ms in the audit, 89 in the trial; the tabs again) and
  `AreaChoiceMeasureTests` (the panel Tabs in an area, 956 ms in the audit, not tried). Both ran in the probe, large project,
  medians: the tab Textures the first time 480 ms, then 30. The tab Entities again 198, then 14. The tab Textures again 77, then 6.
  The panel Tabs in an area 1013, then 20. The checks of both measures pass with the fix.
- The owner checks: (1) the tab Entities of a large project: the entries, their gaps and the handle at the bottom look the same.
  (2) The wheel moves by one line. (3) Down, Up, Home and End: the selected entry stays in view. (4) A drag of the handle makes the
  list taller by whole entries. (5) The list of the textures of an entity, and the engines of the Network panel, look the same.
- Risks, checked:
  - The drag of an entry: no user of `ListBoxCMiX` drags an entry. The drag of the handle changes the height of the list, and the
    probe gives the same height.
  - The scroll to the selected entry: `AutoScrollToSelectedItem` is false in the theme. A selection by the program scrolls the
    list neither today nor with the fix (probe).
  - The keys: today the list does not follow the keys. With the fix it does (probe). This is a change that the operator sees.
  - Entries of different height: `ListBoxCMiX` computes its height from one entry height (`ControlHeightMD`), so its entries have
    one height today. `ScrollStep` uses the same fact.
  - Type to search: no list of CMiX sets `IsTextSearchEnabled`. The search of the Add menu is its own control.
  - Popups that size to their content: not touched, see the table.
  - Code that reads the entries: `EntryNumber` sets the number when an entry is prepared and when its index changes, so a
    recycled entry gets its new number. `PanelNetwork` already reads only the built entries.
  - The tests that exist: 75 tests of CMiX.UI and 141 of 142 tests of the Studio pass with the panel in `ListBoxCMiX`. The one
    that fails is `PanelNetworkTests.Scroll_ThroughEnginesOfEachState_ShowsEachLineAsANewOne`: it compares the engines with a
    second `ListBoxCMiX` that must build every line, and that list now builds 6 of 42. The step gives that list of the test the
    panel `ItemsPanelEntries`.

### Step 2.4. The inspector shows the layer first, then the bodies of its cards (complexity 4)

The user sees: a click on a layer shows its sections and the headers of its filter cards at once. The bodies of the cards come
directly after, from the top. A closed card costs nothing, as today.

Blender builds only the panels in view of its properties editor at each redraw, so it has no such step. Avalonia keeps the controls,
so CMiX builds them, and the question is only when.

```
BEFORE                                  AFTER
┌─────────────────────────────┐         ┌─────────────────────────────┐
│ Click on "Layer 2"          │         │ Click on "Layer 2"          │
└──────────────┬──────────────┘         └──────────────┬──────────────┘
               ▼                                       ▼
┌─────────────────────────────┐         ┌─────────────────────────────┐
│ Sections, 3 card headers,   │         │ Sections, 3 card headers    │
│ body of Blur, body of Wave  │         │ first frame, about 90 ms    │
│ with 2 modulators, body of  │         └──────────────┬──────────────┘
│ Mosaic                      │                        ▼
│ first frame, 320 to 480 ms  │         ┌─────────────────────────────┐
└─────────────────────────────┘         │ Body of Blur, then Wave,    │
                                        │ then its 2 modulators, then │
                                        │ Mosaic. Keys and the mouse  │
                                        │ work between two bodies     │
                                        └─────────────────────────────┘
```

```xml
<!-- ListCardModifier.axaml, before -->
<ui:Card.Content>
    <ContentControl Content="{Binding}" />
</ui:Card.Content>

<!-- after -->
<ui:Card.Content>
    <ui:ContentControlInTurn Content="{Binding}" />
</ui:Card.Content>
```

```csharp
// CMiX.UI/Controls/Collection/ContentControlInTurn.cs, new
// Shows its content one job after it enters the window, so a list of cards shows its headers first.
public class ContentControlInTurn : ContentControl
{
    private bool waits;
    private bool wasShown;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (wasShown)
            return;

        IsVisible = false;
        waits = true;
        Dispatcher.UIThread.Post(Show, DispatcherPriority.Background);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        waits = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void Show()
    {
        if (!waits)
            return;

        waits = false;
        wasShown = true;
        IsVisible = true;
    }
}
```

- Why in the card, and not in the template of the view as the trial of the audit: the card and its header exist at once, so the
  selection, the focus (`ListCard.FocusTarget` uses the header), the drag handle and the context menu of a card work in the first
  frame. The same card serves the filters, the modifiers and the modulators, so all three gain. No placeholder height to guess.
- No queue and no static state: the dispatcher runs the Background jobs in the order of their post, and it runs input and a frame
  first (probe).
- Compared with the nearest control, `ContentControl`: the same theme (`StyleKeyOverride`), the same content and templates. The
  only new part is the wait of one job before the first show. After the first show it is a plain `ContentControl`: a card that
  moves in its list does not wait again.
- The scroll place of the inspector. With late bodies the content is short in the first frame, so the scroll offset falls to 0
  (probe). The cure, in `PanelInspector`: the content keeps its height until the bodies are in. The probe with the cure: the
  offset stays 600 after another layer, as today, and the first frame costs the same (93 to 95 ms).

```csharp
// PanelInspector, new. ContextIdle is below Background, so the job runs after the last body.
private void OnEditorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
{
    if (e.Property != ContentControl.ContentProperty)
        return;

    editor.MinHeight = editor.Bounds.Height;
    Dispatcher.UIThread.Post(ReleaseEditorHeight, DispatcherPriority.ContextIdle);
}

private void ReleaseEditorHeight() => editor.ClearValue(MinHeightProperty);
```

- With the cure, an item that is shorter than the item before it has an empty space below it until the bodies are in. Then the
  scroll range gets its real size, as today.
- Files: `CMiX.UI/Controls/Collection/ContentControlInTurn.cs` (new), `CMiX.Studio.Avalonia/Views/Modulation/ListCardModifier.axaml`,
  `CMiX.Studio.Avalonia/Views/Shell/Areas/PanelInspector.axaml.cs`, `docs/ui-library.md` (one paragraph),
  `CMiX.UI.Tests/Controls/Collection/ContentControlInTurnTests.cs` (new), `ListCardModifierTests`, `PanelInspectorSelectionTests`,
  `InspectorMeasureTests`.
- Names: `ContentControlInTurn` is new: question 5.
- Tests: `Attach_ToAWindow_ShowsNoContentBeforeTheNextJobAndTheContentAfterIt`, `Attach_TwoControls_ShowsOnePerJob`,
  `Detach_BeforeItsTurn_BuildsNoContent`, `Attach_AgainAfterTheFirstShow_ShowsTheContentAtOnce` (two times),
  `Inspect_ALayerWithFilters_ShowsTheHeadersInTheFirstFrameAndEveryBodyAfterThePump`,
  `Inspect_AnotherLayerWhileBodiesWait_ShowsOnlyTheBodiesOfTheNewLayer`, `Inspect_AnotherLayerWhenScrolledDown_KeepsTheScrollOffset`
  (two times), `Remove_TheInspectedLayerWhileBodiesWait_GivesNoError`. Tier 1: ContentControlInTurn, ListCard, Card,
  ListCardModifier, ListCardModifierPopup, PanelInspector (all its test classes), GapRuleTests, StackGapTests,
  StitchedSettingsTests, PanelInspectorInsetTests, ExpanderStateTests, FolderTests, OneTypePerFileTests.
- Measure: `InspectorMeasureTests`, "Click a layer, after a filter with 2 modulators" (348 ms in the audit). Today its act runs
  every job, so it cannot see the gain. The step splits it in two lines: "until the layer shows" runs the jobs down to the Input
  priority (`Dispatcher.UIThread.RunJobs(DispatcherPriority.Input)`), "until every card shows" runs all jobs. The probe gave 320 to
  484 ms for the first line today, 85 to 101 with the fix, and 273 to 364 for the bodies. `TreeDuplicateLayerMeasureTests` and
  `TreeGroupMeasureTests` (undo of a group) gain the same part.
- The owner checks: (1) click a layer with filters in a large project: the headers show at once, the bodies directly after.
  (2) Scroll the inspector down, click another layer: the inspector stays at its place. (3) Click five layers fast, one after the
  other: only the last one fills. (4) Tab and the arrow keys go through the card headers as before. (5) Add a filter: its card
  shows open. (6) Drag a card to another place in its list: its body does not blink.
- Risks, checked:
  - Focus: the headers exist in the first frame. `PanelInspectorSelectionTests` and `ListCardModifierTests` pass with late bodies.
  - The scroll position: lost without the cure, kept with it (probe, above). 600 tests of the inspector and its views pass with
    late bodies and the kept height together.
  - Tests that expect the cards at once: none found. 748 tests of the Studio pass with late bodies and 0 fail: ListCardModifier,
    GapRuleTests, every test class of PanelInspector, StitchedSettingsTests, the expander tests, and every view test of the
    modulation, the texturing and the compositing. They pump the dispatcher before they read a body, and the pump runs the
    Background jobs. A new test that reads a body with no pump fails: the step says it in `docs/ui-library.md`.
  - A fast change of the selection while bodies arrive: the waiting bodies of the old item never build (probe: 3 waited, 0 of them
    showed, the 5 of the new layer showed).
  - A removal of the item while bodies wait: no error, the inspector shows the parent (probe).
  - A filter with 100 modulators: its 100 modulator cards are bodies in turn too, so the 2.7 to 3.8 s of the audit become many
    short jobs with input between them. Not measured: see "Left out".

## Not proven

- That the mixed load passes after phase 1. The old errors are gone in the trial. The script of two of its scenes must follow the
  new behavior first (steps 1.2 and 1.3).
- Step 1.1 alone. The guard ran only together with step 1.2.
- An engine with the hold of step 2.2. No probe ran an engine in vvvv.
- The XAML form of the half gap in the theme of `ListBoxCMiX` (step 2.3). The probe gave the gap from the code of the control.
- A filter with 100 modulators after step 2.4. Not measured.
- The times are from a computer that was not quiet. Each step measures again before and after, with its own measure.

## Left out

| Item | Advice |
|---|---|
| `ServerGarbageCollection` | Not now. It gave 182 to 119 ms per click, for 3.4 GB in place of 2.0 GB, and the engine and vvvv run on the same computer. Measure again after step 2.4, which removes most of the memory of a click |
| The page Keymap of Preferences (97 to 182 ms) | Not now. It is near the limit, the cause is not known, and the operator opens it seldom |
| The panel Tree in an area (264 to 534 ms) | Not now. The cause is not known. First the profiler, in a plan of its own |
| The edge drag beside the inspector (38 ms for a limit of 16) | After step 2.4, measure again. The fix (lay out only the cards on screen) is a larger change of `ListCard`, in a plan of its own |
| A filter with 100 modulators (2.7 to 3.8 s) | Measure again after step 2.4. When it is still slow, the modulator list needs the fix of step 2.3 for cards, in a plan of its own |
| The check of `ProjectPullMeasureTests` that is too strict | Do it with step 2.2, as a commit of its own: the check accepts that the click can be the longest stop. It is a change of a measure, not of the Studio |
| The Add menu (93 to 98 ms, it builds all its entries at each open) | Not now. It is at the limit, and `ListGroupedSearch` has groups and its own keys: step 2.3 does not fit it as it is |
| The click of a Load from engine (287 ms, the hash of the project) | Not now. A hash in the background changes the check of unsaved changes: a plan of its own |
| An exception during a drop goes only to the debug output (task `6f3s`) | It stays its own task. Step 1.1 refuses a drop with a text in the Log, and it catches no exception |

## Open questions

1. The order of phase 2. Advice: tree, visibility, lists, inspector, as the steps 2.1 to 2.4 above. The owner named inspector first.
2. Two Studios on one show. Do two operators change one show at the same time at Dataland? Advice: no new code now. The limit goes
   into `docs/sync.md` (step 1.4). When the answer is yes, a plan of its own: the Network panel shows the other Studio, and the
   Studio says "Not in sync" when an entry of another Studio comes for a list while an own entry for that list waits (complexity 4).
3. The key of the new panel template. Candidates: `ItemsPanelEntriesInView`, `ItemsPanelEntriesVirtual`, `ItemsPanelEntriesScrolled`.
   Advice: `ItemsPanelEntriesInView`. The documents of CMiX already say "builds only the visible lines".
4. The text of the Log for a refused drop. Candidates: "The place is no longer in the project", "The item is no longer in the
   project". Advice: the first. `TreeDropText.DescribeRefusal` puts it after its own sentence, as for the other refusals: Cannot move
   "Entity 1" to "Layer 4". The place is no longer in the project.
5. The name of the new control. Candidates: `ContentControlInTurn`, `ContentControlDeferred`, `ContentControlLate`. Advice:
   `ContentControlInTurn`. "Late" is the word for an engine that is behind.
6. The undo key during a drag. Blender ignores it during a drag. After step 1.2 the undo is safe during a drag in CMiX, and the
   tree follows it. Advice: keep the key. To block it is one line more in `Main` when the owner wants the way of Blender.

## The end of the plan

One run of tier 2, once: Core, UI and Studio (CMiX.Core, CMiX.UI and the Studio changed). Then the measures of the steps, each alone
with its filter and `CMIX_MEASURE` set, and the mixed load: it must find no error. The owner removes the scratch copy
`D:\scratch\CMiX\51603c-fixes`.
