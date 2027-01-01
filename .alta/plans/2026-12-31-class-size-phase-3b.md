---
title: Split the enormous classes, phase 3b, the rows of the tree
status: done
created: 2026-12-31
summary: TreeNode goes from 512 lines in 4 files to one file of about 225, and PanelTreeEntries from 412 lines in 2 files to one file of about 291. The tree does the same as today.
---

# Phase 3b: the rows of the tree

Overview: `2026-12-31-class-size.md`.

## Purpose

The operator at Dataland sees no change. After this phase no class of the tree is over the limit: a change of the eye of a row, of its search mark or of
its children is a change in one small class.

## What is true today

Measured on commit `580315a55`. All the files were read.

- `TreeNode`, one row, has 512 lines in 4 files. Jobs: what the row is, its children, its search marks, hidden and solo, the marks of a drag.
- `PanelTreeEntries`, the control that draws the rows, has 412 lines in 2 files. Jobs: the properties, the scroll, the watch of changes, the places, the rebuild.
- Four things in `TreeNode` have no reader. They came with the old tree view, which is gone: `IsFresh`, `IsOnCursorBranch`, `IsDropBlocked`, and the
  event of `HiddenCount`. Each cursor move still walks all the parents two times to set `IsOnCursorBranch`.

## The design

```
BEFORE                                 AFTER
TreeNode, 512 lines                    TreeNode, about 225 lines: what the row is
                                       ├── Search        the marks of the search
                                       ├── Visibility    the eye, solo, hidden parents
                                       └── its children follow the lists

PanelTreeEntries, 412 lines            PanelTreeEntries, about 291 lines: the control
                                       ├── a watch       a row or a toggle changed
                                       ├── the scroll    which rows are in view
                                       └── the places    where a row goes
```

- The pattern is Extract Class, as in phase 3. Each member keeps its name: `node.IsHidden` becomes `node.Visibility.IsHidden`.
- `Children` stays on `TreeNode`. The new class only fills it.
- The marks of a drag, the cursor and the inspected mark stay in `TreeNode`: 40 lines. A class for them has no gain.
- 108 lines of `PanelTreeEntries` are the properties of the control. Avalonia needs them there, so this class stays near the limit.

## Proof

A probe of the whole phase in a scratch copy of commit `580315a55`:

| Claim | Result |
|---|---|
| Both classes are one file under 300 lines | `TreeNode` 225, `PanelTreeEntries` 291 |
| The tree does the same | 2051 tests of the tree, the window and the side panel passed, 0 failed |
| Two tests must change | `IsSearchParent_...RaisesItsChange` and `IsMutedBySolo_...RaisesPropertyChanged` listen to the part, not to the row |
| The four unused things can go | It builds without them, and the same tests passed |
| `TogglesRow` can have the check of the build | It builds, and its tests passed |
| `EntryTree` cannot have it | During a drag a row can show a new scene, which is no `TreeNode`. With the check, its name was empty and one test failed |
| A wrong name in `EntryTree` is still found | 7 tests of `TreeSearchLookTests` and `BindingIntegrityTests` fail |

The speed was not measured. Each row gets three more small objects, and the panel listens to three objects per row in place of one. Step 3b.4 measures it.

## Names

| Name | Change | Reason |
|---|---|---|
| `TreeNodeSearch`, `TreeNodeVisibility`, `TreeNodeChildren` | New, `Tree/Nodes` | A part of `TreeNode`, named after its job |
| `TreeEntriesWatch` | New, `Views/Tree` | It uses `TreeNodeWatch`, and adds the toggles of the view |
| `TreeEntryScroll`, `TreeEntryPlaces` | New, `Views/Tree` | Beside `TreeEntryControls` and `TreeEntrySlide` |
| `TreeSearchFilter.For` | New | The one place that joins the toggles and the search |
| `PanelTreeEntries.Top` | Moves to `TreeEntryPlaces.Top` | An attached property is next to what it serves |
| `RealizedEntries`, `RealizedEntryOf`, `ShownPlaceOf`, `AddLineSource` | Leave `PanelTreeEntries` | They only pass the call on. The caller asks `Controls` or `Surfaces` |
| `IsFresh`, `IsOnCursorBranch`, `MarkCursorBranch`, `ClearCursorBranch`, `IsDropBlocked`, `RaiseHiddenCountChanged` | Removed | No reader |

No name is in a patch, a preset or on the wire.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| The parts of a row | `EntryCounts`, `BadgesState` | New, same form: a part that the row makes |
| The watch | `TreeNodeWatch` | Use it, and add the toggles around it |
| The filter | `TreeSearchFilter` | Extend |
| The scroll and the places | `TreeEntryWindow`, `TreeLayout` | New: these two are pure numbers, and the new parts read the controls |

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The pattern is chosen in the overview |
| 2 | A library or a platform | No | The probe proves the check of the build and its limit |
| 3 | Published knowledge | No | No algorithm |
| 4 | The owner | Yes, done | "Sources" of the overview |

## Cases

The step of the part finds the test of each row, and writes it when there is none.

| Case | Result |
|---|---|
| Add an item | The row and its parents open |
| Load a project | The rows come closed |
| A list is replaced | Only its rows change. The rows of the other lists of the item stay |
| Remove a row | The tree hears it before the row goes, and the row stops listening |
| Solo a row | Its siblings look muted, and the rows under them know it |
| Hide a parent | The toggles of the rows under it look grey |
| Rename a row in a search | The match changes |
| "Visible Only" is on, hide a row | The row leaves the view |
| Change the toggles of one tree panel | The other tree panel does not change |
| Scroll far | Only the rows near the view have a control |
| Close and open the panel | The rows follow the project again, one time |
| Drag into a group with no scene | The new scene shows its name |

## Steps

Each step also lowers the lines of its class in `ClassSizeTests.cs`, and corrects `docs/tree.md`. Each step changes the callers with the build: the compiler
gives the line and the column of each old path.

### - [x] Step 3b.1. The unused members go (complexity 2), `8dd7586e8`

Commit: `Removes the members of TreeNode that nothing reads`

Files: `TreeNode.Look.cs`, `TreeNode.Children.cs`, `TreeNode.Visibility.cs`, `EntryCounts.cs`, `TreeSelection.cs`.

```csharp
// Before
TreeNode.ClearCursorBranch(oldValue);
TreeNode.MarkCursorBranch(newValue);
OnTargetChanged();
// After
OnTargetChanged();
```

### - [x] Step 3b.2. The search marks (complexity 3), `8c6c1460d`

Commit: `Moves the search marks of a row into TreeNodeSearch`

Files by hand: `TreeNodeSearch.cs` (new), `TreeNode.cs`, `TreeNode.Look.cs`, `TreeNodeWatch.cs`, `EntryTree.axaml`, `ProjectTreeSearchTests.cs`.

```csharp
// Before
return node.IsSearchMatch || node.HasSearchMatchBelow;
// After
return node.Search.IsSearchMatch || node.Search.HasSearchMatchBelow;
```

### - [x] Step 3b.3. Hidden and solo (complexity 3), `c223e1878`

Commit: `Moves the hidden and solo state of a row into TreeNodeVisibility`

Files by hand: `TreeNodeVisibility.cs` (new), `TreeNode.Visibility.cs` (goes), `TreeNode.cs`, `EntryCounts.cs`, `TreeNodeWatch.cs`, `TogglesRow.axaml`, `TreeNodeTests.cs`.
`TogglesRow` gets the check of the build.

```xml
<!-- Before -->
ui:EntryState.IsUnderHiddenParent="{Binding IsUnderHiddenParent}"
<!-- After -->
ui:EntryState.IsUnderHiddenParent="{Binding Visibility.IsUnderHiddenParent}"
```

### - [x] Step 3b.4. The children (complexity 3), `5e05dc52b`

Commit: `Moves the children of a row into TreeNodeChildren`

Files by hand: `TreeNodeChildren.cs` (new), `TreeNode.Children.cs` and `TreeNode.Look.cs` (go), `TreeNode.cs`, `TreeList.cs`.

```csharp
// Before
lists = shownGroups.Select(shown => new TreeList(this, shown)).ToArray();
// After
children = new TreeNodeChildren(this, host, shownGroups);
```

`TreeNode` is one file now, and leaves the two lists of `ClassSizeTests.cs`. Then measure: `TreeMeasureTests` and `TreeSearchEditMeasureTests`, before the phase
and now, on the committed code. When a time is more than 10 % slower in two runs, stop and report.

Result: two times are over the limit. Three runs each, in ms, in the large project with a search:

| Action | Without the phase | With steps 3b.1 to 3b.4 | With step 3b.4b in a scratch copy |
|---|---|---|---|
| Add a filter | 75, 74, 68 | 87, 84, 80 | 74, 75, 71 |
| Remove a filter | 28, 26, 29 | 35, 37, 34 | 33, 26, 25 |

### - [x] Step 3b.4b. The watch makes each handler one time (complexity 1), `31c270350`

Commit: `Makes the handlers of TreeNodeWatch one time`

File: `TreeNodeWatch.cs`. At each rebuild it made a new handler for each subscription, for three objects per row in place of one. Then measure again: three runs, against the copy without the phase.

```csharp
// Before
node.PropertyChanged += OnNodeChanged;
// After
node.PropertyChanged += nodeChanged;
```

Result, three runs each, in ms, without the phase and with step 3b.4b: add and remove a filter are within the limit in most of the runs. The end of a search differs:

| End of a search | Normal settings | `DOTNET_GCgen0size=0x10000000` |
|---|---|---|
| Medium project | 17, 17, 18 and 31, 37, 32 | 16.5, 18.2, 16.8 and 18.9, 17.0, 16.6 |
| Large project | 40, 38, 41 and 32, 33, 39 | 20.9, 21.8, 21.8 and 22.1, 21.6, 22.5 |

With the setting, the memory is cleaned one time in both copies, and the times are equal. So the difference is the moment of the cleaning, not the code.

### - [x] Step 3b.5. The watch and the filter (complexity 3), `c92a4e0e8`

Commit: `Moves the watch of the rows and of the toggles into TreeEntriesWatch`

Files by hand: `TreeEntriesWatch.cs` (new), `PanelTreeEntries.cs`, `TreeSearchFilter.cs`.

```csharp
// Before
watch.Changed += OnTreeChanged;
watch.HiddenChanged += OnHiddenChanged;
WatchViewSettings(ViewSettings);
// After
watch.Start(ViewSettings);
```

### - [x] Step 3b.6. The scroll and the places (complexity 3), `96addf41d`

Commit: `Moves the scroll and the places of the rows into their own classes`

Files by hand: `TreeEntryScroll.cs`, `TreeEntryPlaces.cs` (new), `PanelTreeEntries.Properties.cs` (goes), `PanelTreeEntries.cs`, `TreeSurfaces.cs`, `TreeEntrySlide.cs`,
`TreeEntryControls.cs`, `TreeAddScreen.cs`.

```csharp
// Before
child.Arrange(RectOf(child, finalSize.Width));
// After
child.Arrange(TreeEntryPlaces.RectOf(child, finalSize.Width, Sizes));
```

`PanelTreeEntries` is one file now, and leaves the two lists of `ClassSizeTests.cs`.

### - [x] Step 3b.7. Compare and combine (complexity 2), `30cf27749`, and `8e010c5d6` for one space

Commit: `Combines the icon names of a row and its edits of the visibility`

- `EntryIconKey` returns `IconKey`. The two become `IconKey`.
- `TreeEdit` has one user after phase 3, `TreeHideCommands`. Its two methods go there, and `TreeEdit` goes.

```csharp
// Before
edit.ToggleHide(node);
// After
value.Value = !value.Value;
```

## Before the phase

No other session has an open change in `Tree` or `Views/Tree`. Another session changes the preview now. This phase does not touch those files.

## End of the phase

Only the Studio changes. So one time at the end: the Studio suite and the UI suite. Then `build/structure-signs.ps1`.

Result on 2027-01-01, in a clean copy of `37b4cbe17`:

- UI suite: 3512 passed. Studio suite: 6077 passed, 32 skipped (the measures). 0 failed.
- `TreeNode` has 212 lines and `PanelTreeEntries` 293, one file each.
- Speed: no action is more than 10 % slower in most of the runs with both settings. With the normal settings, only the accepted end of a search in the medium project is: 25, 29, 21 and 33, 32, 32 ms.
  With the other setting, one page of scroll in the medium project is: 3, 6, 4 and 8, 9, 7 ms. With the normal settings it is not.
- `structure-signs.ps1`: two warnings. `Views/Assets/Mesh` and `Views/Entities` changed 11 times together (limit 10). 40 types have most users in one other folder (no limit).

What the owner looks at in the Studio:

- Hide a layer, then solo another one. Look at the eyes of the rows under them.
- Turn "Visible Only" on, hide a row, then show it again.
- Search a word: the letters light up, and the parents are dim.
- Drag an entity onto a group with no scene: the new scene shows its name.
- Scroll a long tree fast, up and down.

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | The eye writes the same value |
| 3 | VL patches | No | The classes are only in the Studio |
| 4 | The engine in a show | No | The engine has no tree |
| 5 | A new shared part | No | The parts are for this one tree |

Five no. I advise no review.

## Answers of the owner, 2026-12-31

1. Go for this phase as written, with its names and with no review.
2. "Yes, add the fix and go on": step 3b.4b. The end of a search in the medium project may stay about 5 ms slower. Another action over 10 % in most of the runs
   stops the phase. The end of the phase measures again.
3. 2027-01-01, "yes, go on": the difference at the end of a search is accepted. The measure at the end of the phase uses the two settings, three runs each.
   An action is slower only when it is more than 10 % slower in most of the runs with both settings. Then the phase stops.
