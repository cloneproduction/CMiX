---
title: Split the enormous classes, phase 4, the edits of a list
status: done
created: 2027-01-01
summary: The edits of a list leave PrefabManager for ListEdits. PrefabManager goes from 325 lines to about 177. The static ListEdit of the Studio goes. The lists do the same as today.
---

# Phase 4: the edits of a list

Overview: `2026-12-31-class-size.md`. Task: `r462`, which ends with this phase.

## Purpose

The operator at Dataland sees no change. After this phase a change of an edit (add, duplicate, move, remove) is in one class,
and a change of what a list is (its items, its selection, its file, its messages) is in another one.

## What is true today

Measured on commit `f3ab1cbc0`.

- `PrefabManager` has 325 lines. About half of them are edits that make an undo step.
- `ListEdit` in the Studio is a static class of 24 lines. It only passes the calls on, except "move to the top" and "move to the bottom".
- 1350 calls in 239 files use an edit. The compiler found them: 12 files are code, the others are tests.
- No patch uses an edit. No code takes the name of an edit as text.

## The design

```
BEFORE                               AFTER

┌───────────────────────┐            ┌───────────────────────┐
│ Button, tree, menu    │            │ Button, tree, menu    │
└───────────┬───────────┘            └───────────┬───────────┘
            ▼                                    ▼
┌───────────────────────┐            ┌───────────────────────┐
│ ListEdit              │            │ ListEdits             │
│ passes the call on    │            │ one undo step         │
└───────────┬───────────┘            └───────────┬───────────┘
            ▼                                    ▼
┌───────────────────────┐            ┌───────────────────────┐
│ PrefabManager         │            │ PrefabManager         │
│ items, rules, edits   │            │ items, rules          │
└───────────────────────┘            └───────────────────────┘
```

- A list gives its edits: `list.Edits.AddItem(type)`. The list makes them one time, through `ListEditsFactory`, as it gets its `IItemList` today.
- The rules stay in the list: `CanAddExistingItem`, `CanRemoveItem`, `CanDuplicateItem`, `CanMoveItemUp`, `CanMoveItemDown`.
- The selection stays in the list: `SelectedItem`, `SelectAt`, `ClearSelection`. The patches read it.
- What makes no undo step stays in the list: `AddItemFromModel`, `ClearItems`, `LoadItem`, `LoadFrom`, `Receive`, `ToModel`.
- `SelectedItem = item` calls `Edits.AddExistingItem(item)`. Today the two hold the same lines.

## Proof

A trial of the whole phase in a scratch copy of `f3ab1cbc0`:

| Claim | Result |
|---|---|
| The two classes are small | `PrefabManager` 177 lines, `ListEdits` about 180 |
| The script changes the calls | 1350 of 1350, and the build passes with no correction by hand |
| The lists do the same | Core: 5904 passed, 3 skipped, 0 failed. Studio: 6077 passed, 32 skipped, 2 failed |
| The 2 failures are lists of names in tests | `ClassSizeTests`: the line of `PrefabManager` must go. `TransactionRuleTests`: a line for `ListEdits` must come |

Each list gets one more small object. The measure of step 4.1 shows that the time to open a project stays the same.

## Names

| Name | Change | Reason |
|---|---|---|
| `ListEdits` | New, `CMiX.Core/Prefabs/Managers` | "List" is the word of `ARCHITECTURE.md` for a `PrefabManager`. Beside `ListRules` |
| `ListEditsFactory` | New, same folder | Same form as `ItemListFactory` |
| `PrefabManager.Edits` | New | The way to the edits |
| `AddItem`, `AddItemAt`, `AddExistingItem`, `DuplicateItem`, `RemoveItem`, `RemoveEverywhere`, `MoveItem`, `MoveItemTo`, `MoveItemUp`, `MoveItemDown`, `MoveItemToManager` | Move to `ListEdits`, same names | Each one is an undo step |
| `MoveItemToTop`, `MoveItemToBottom` | Move from `ListEdit` to `ListEdits` | The same family |
| `ListEdit` | Removed | It only passes the call on |

`PrefabManager`, `SelectedItem`, `ManagerData`, the models and the messages do not change.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| The edits of a list | `PrefabManager`, in `docs/parts.md` | Move. The line of `docs/parts.md` names `ListEdits` |
| The way to make them | `ItemListFactory` | New, same form |

## The steps

### - [x] Step 4.1. The edits get their class (complexity 3)

Commit: `b1b89aac8` `Moves the edits of a list into ListEdits`

Files: `ListEdits.cs`, `ListEditsFactory.cs`, `PrefabManager.cs`, `CMiXServiceCollectionExtensions.cs`, `TransactionRuleTests.cs`, `ClassSizeTests.cs`.

The old methods of `PrefabManager` stay for this step only, and pass the call on.

```csharp
// Before, in PrefabManager
public void RemoveItem(IControl control) => RemoveFrom(Collection, control);
// After
public void RemoveItem(IControl control) => Edits.RemoveItem(control);
```

`ListEdits` has 6 constructor parameters, over the advice of 5. `PrefabManager` goes from 7 to 6. The edits use the transactions of their list.

Measure before and after: `ProjectMeasureTests`, three runs each, with the normal settings and with `DOTNET_GCgen0size=0x10000000`.
More than 10 % slower in most of the runs with both settings: stop and report.

Result: no action of the 32 is over the limit. The open of the large project (build the objects and the tree), the median of each run in ms:

| Setting | Before | After |
|---|---|---|
| Normal | 395, 391, 388 | 404, 394, 397 |
| `DOTNET_GCgen0size=0x10000000` | 285, 271, 273 | 296, 265, 270 |

### - [x] Step 4.2. The callers use the edits (complexity 3, one command)

Result: 1356 calls in 241 files. `PrefabManager` has 177 lines.

Commit: `004a5a46e` `Calls the edits of a list through ListEdits`

The script of the trial marks the old methods as obsolete, builds, reads the place of each call from the compiler, and writes `.Edits` there.
Then the old methods go from `PrefabManager`. The executor makes the whole step in a clean copy of the commit, and copies it to the repo in one command.

```csharp
// Before
layers.AddItem(typeof(Layer));
// After
layers.Edits.AddItem(typeof(Layer));
```

### - [x] Step 4.3. Combine: the static ListEdit goes (complexity 2)

Commit: `5346cdb50` `Removes ListEdit, the edits are in ListEdits`

Files: `ListEdits.cs`, `ListEdit.cs`, `TreeItemCommands.cs`, `EntryMenuActions.cs`, `ListEditTests.cs`, `MoveItemTests.cs`.

```csharp
// Before
ListEdit.MoveItemToTop(place);
// After
place.List.Edits.MoveItemToTop(place.Item);
```

The tests of the top and the bottom move to `MoveItemTests` of Core. The test of `TargetPlace` goes to `TargetPlaceTests`.
A test that Core has already goes, and the report names it.

### - [x] Step 4.4. The documents (complexity 1)

Commit: `0d66b0e33` `Describes ListEdits in the documents`

Files: `ARCHITECTURE.md` (the flow "A list changes", the parts), `docs/DEVELOPMENT.md`, `docs/parts.md`, `docs/tree.md`, `docs/popups.md`. Each sentence is corrected in place.

## Before the phase

- No other session has an open change in a file of step 4.2. That step changes about 230 test files, so the other sessions
  get a message before it starts and after its commit: `list.AddItem` becomes `list.Edits.AddItem`.

## End of the phase

Core changes. So one time at the end: the Core suite and the Studio suite. Then `build/structure-signs.ps1`, and task `r462` is complete.

Result, on a clean copy of `0d66b0e33`:

- Core: 5912 passed, 3 skipped, 0 failed. Studio: 6179 passed, 32 skipped, 0 failed.
- `PrefabManager` has 177 lines and `ListEdits` has 179. No class of this phase is in the lists of `ClassSizeTests`.
- `structure-signs.ps1`: one warning. `Views/Assets/Mesh` and `Views/Entities` change together 10 times, limit 10. This phase changes no file there.

What the owner looks at in the Studio:

- Add a layer, duplicate it, move it up and to the bottom, remove it. Undo each one.
- Drag a filter from one entity to another, then undo one time.
- Duplicate a group: its items are new. Duplicate an entity: it keeps the same textures.
- Use "Remove" in the Repository on a texture that two entities wear, then undo.

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The owner chose the pattern on 2026-12-31. The sources are in the overview |
| 2 | A library or a platform | No | Classes of CMiX only |
| 3 | Published knowledge | No | No algorithm |
| 4 | The owner | No | Answered in the overview |

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | The same undo steps call the same `IItemList`. The Core tests pass |
| 3 | VL patches | No | No patch names a method that moves. `SelectedItem` and `ManagerData` stay |
| 4 | The engine in a show | No | An edit runs in the Studio. The engine receives through `ListMessageApplier`, which does not change |
| 5 | A new shared part | No | It is the same code at a new place, with the same tests |

Five no. I advise no review. The overview said yes on question 3 before the search of the patches.

## Answers of the owner, 2027-01-01

Go for this phase, with the name `ListEdits` and with no review. Everything is clean at the end, so the owner can archive the sessions.
