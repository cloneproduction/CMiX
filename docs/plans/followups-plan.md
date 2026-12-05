# Plan: the open follow-ups

The open follow-ups that can start now. Each item that waits for a trigger stays held and is not in this plan:
the command registry, `ControlReference<T>`, `PrefabCatalog`, `MessageMoveItem` by id, ModelWatch, step 5.3,
and the protocol 1 compaction. The UI kit is not in this plan.

Cx is the complexity: 1 goes to Sonnet, 2 to 4 go to Opus, 5 stays with the main agent.

## Checked in the code, 2026-12-04

- `LFOModulatorModel.cs` has a BOM. Its SPDX line is there. The note was wrong about the SPDX line.
- `InMemorySyncStore.ReadRangeCalls` has no user. It is dead code, so the step removes it and does not count `ReadOldestAsync`.
- LF line ends: the index holds LF for all 1667 `.cs` files (`* text=auto`). 73 files have LF in the working copy only.
  A change of these files makes no diff, so the item is closed with no commit.
- `TreeNode.IsDragSource` and `DragLook.IsSource` have no reader. `TreeDragState` computes `isSource` for them only.
- `TreeEdit.Duplicate` and `TreeEdit.Remove` copy the lambdas of `PrefabRowMenu`.
- The held test cleanup findings are still in `ControlRoundTripTests.UnsavedPaths` and `ResetTests.ResetGaps`.

## Phase 1: small cleanups, no behavior change

| Step | Cx | Change | Tests |
|---|---|---|---|
| 1.1 | 1 | Remove the BOM of `LFOModulatorModel.cs` | Build |
| 1.2 | 1 | Remove `ReadRangeCalls` and `_readRangeCalls` from `InMemorySyncStore` | `SyncPeerTests` |
| 1.3 | 2 | Remove `TreeNode.IsDragSource`, `DragLook.IsSource` and the `isSource` of `TreeDragState` | `TreeDragStateTests`, `TreeNodeTests`, tree drag tests |
| 1.4 | 2 | `ListEdit.DuplicateItem(place)` and `ListEdit.RemoveItem(place)`. `PrefabRowMenu` and `ProjectTree.Commands` call them. `TreeEdit` loses its two methods | `ListEditTests`, `PrefabRowMenuTests`, `ProjectTreeCommandsTests` |

1.2

```csharp
// before
public int ReadRangeCalls => _readRangeCalls;
Interlocked.Increment(ref _readRangeCalls);
// after: both lines are gone
```

1.3

```csharp
// before
public readonly record struct DragLook(bool IsSource, bool HasTargetBelow, string? BlockReason)
node.ShowDragLook(new DragLook(isSource, below, reason));
// after
public readonly record struct DragLook(bool HasTargetBelow, string? BlockReason)
node.ShowDragLook(new DragLook(below, reason));
```

1.4

```csharp
// before, PrefabRowMenu
Row(DuplicateId, "Duplicate", "Duplicate", place => place.List.DuplicateItem(place.Item))
// before, TreeEdit
public void Duplicate(TargetPlace place) => place.List.DuplicateItem(place.Item);
// after, ListEdit
public static void DuplicateItem(TargetPlace place) => place.List.DuplicateItem(place.Item);
public static void RemoveItem(TargetPlace place) => place.List.RemoveItem(place.Item);
// after, PrefabRowMenu and ProjectTree.Commands
Row(DuplicateId, "Duplicate", "Duplicate", ListEdit.DuplicateItem)
ListEdit.DuplicateItem(place);
```

## Phase 2: the held bugs of the test cleanup

Each step removes its line from the exception list. Steps 2.1 and 2.2 change what a model saves or resets:
run `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` before the commit.

| Step | Cx | Change | Tests |
|---|---|---|---|
| 2.1 | 2 | `BeatStepModulator.ToModel` writes `Center` and `Width` | `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 2.2 | 2 | A Composition Reset gives `Opacity`, `BackgroundColor` and `SelectedOutputMappingID` of a new Composition. The defaults come from the model properties | `ResetTests` |
| 2.3 | 2 | `TreeGrab.OnSessionEnded` does nothing after a detach. First a test that detaches during a grab and shows the exception | `TreeGrabTests` |
| 2.4 | 3 | The `IsExpanded` bindings of Texture, Camera, LightEntity, ModelEntity and TextEntity run only with their own DataContext. `BindingIntegrityTests` loses its 4 pins | `BindingIntegrityTests` |

2.1

```csharp
// before: the exception list holds the gap
"BeatStepModulator.Center",
"BeatStepModulator.Width",
// after: ToModel writes them, and the two lines are gone
Center = Center.Value,
Width = Width.Value,
```

2.2

```csharp
// before
"Composition.Compositing.BackgroundColor",
"Composition.Compositing.Opacity",
"Composition.SelectedOutputMappingID",
// after: ResetGaps is empty, Reset loads the defaults that ControlFactory captured
```

## Phase 3: tests

| Step | Cx | Change |
|---|---|---|
| 3.1 | 3 | Find why the Inspector case of `ScrollBarLookTests` fails, then fix the code or the test |
| 3.2 | 3 | Find the race of the `ContextMenuTests` PointerAway family. Fix it, or tell the owner why the test is wrong |

## Phase 4: features, a mockup first

Each step starts with one HTML mockup in `docs/ui-kit/mockups/`. The code starts when the owner says go for the mockup.

| Step | Cx | Change | Question for the owner |
|---|---|---|---|
| 4.1 | 2 | The About screen with the agreed text: a modal dialog, no license screen. Blender opens About from the Blender menu at the left of the top bar | Which menu opens it |
| 4.2 | 4 | The popover of the tree toggle columns: one check box per column (Visibility, Solo, Mask, Filters). Blender: the Filter popover of the Outliner, with its Restriction Toggles | A setting of the user in `InterfaceSettings` (recommended) or of the project |

## Phase 5: decisions, no code before them

| Item | Recommendation |
|---|---|
| Two-phase init: `BeatTimedModulatorBase`, `PrefabManagerBase`, `ControlFactory`, `UpdateOrderProcessor`, `VisibilityProcessor`, `RedisAddressRegistry`, `Project`, `RampViewModel`, `SyncPeer`, `ModulatorOutputWatcher` | Pattern: a startable component (reference: `IStartable` of Autofac). A service with work to start implements `IStartable`, and `AddCMiXCore` starts it once after the provider is built. The simplest option, to keep it as it is, is good enough while no test needs a half built object. Cx 4 |
| View state in Core: `IModifierModel.IsExpanded` is saved | The owner decides if a fold is project data |
| The 10 older style proposals: each one failed a pixel or behavior test | Drop them, or take one at a time with a Before/After mockup |

## Checks for the owner

- In the Studio: the list for phases 3 to 6 of the popup places plan, and what Enter does on the focused + of the tree.
- In vvvv: a solo mutes layers, filters, modifiers and modulators.

## Order

Phase 1, then 2 and 3. Phases 4 and 5 wait for the owner. At the end of the plan: the three suites once.
