---
title: Split the enormous classes, phase 1, the rule and its test
status: done
created: 2026-12-31
summary: A test fails when a class grows over 300 lines, when a listed class grows, or when a class gets a second file. No code of the application changes.
---

# Phase 1: the rule and its test

Overview: `2026-12-31-class-size.md`.

## Purpose

From this day no class grows over the limit, in any session. The operator sees no change.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| The test | `StaticStateTests`: a scan, a list with a reason, and a test that finds old lines of the list | New class with the same form. It reads the files, as `OneTypePerFileTests` does |

A second use of the scan of the files is a copy. The step reads `OneTypePerFileTests` first, and adds one line to "Candidates" of `docs/parts.md`.

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes, done | "Sources" of the overview: the frozen rule of ArchUnit |
| 2 | A library or a platform | No | The test reads text files |
| 3 | Published knowledge | No | It counts lines |
| 4 | The owner | Yes, done | The owner asked for references on 2026-12-31 |

## The rule

- The scan reads each `.cs` file of `CMiX.Core`, `CMiX.Foundation`, `CMiX.UI` and `CMiX.Studio.Avalonia`, without `bin` and `obj`.
- The class of a file is the name before the first dot, in its folder. `OneTypePerFileTests` guards this name already.
- The size of a class is the sum of the lines of its files.
- A class over 300 lines needs a line in the list `Large`, with its ceiling.
- A ceiling is the size of the day, rounded up to the next 25. So a small fix passes and a new job does not.
- A line leaves the list when the class has 300 lines or less. A ceiling goes down when the class is 50 lines or more under it.
- A class with two files or more needs a line in the list `Split`, with its count of files. One more file fails. Fewer files lower the count.
- A new line or a higher ceiling needs a yes from the owner.

## Cases

| Class | In the list | Result |
|---|---|---|
| 300 lines | No | Passes |
| 301 lines | No | Fails: too large |
| 350 lines | Ceiling 350 | Passes |
| 351 lines | Ceiling 350 | Fails: grows |
| 301 lines | Ceiling 350 | Passes: 49 under the ceiling |
| 325 lines | Ceiling 375 | Fails: lower the ceiling (exactly 50 under) |
| 310 lines | Ceiling 375 | Fails: lower the ceiling |
| 300 lines | Ceiling 325 | Fails: take the line out |
| No file | Ceiling 350 | Fails: take the line out |
| Two files of 160 lines | No | Fails two times: 320 lines, and a second file |
| `X.axaml.cs` only | No | Passes: one file |
| 7 files | In `Split` with 7 | Passes |
| 8 files | In `Split` with 7 | Fails: a new file |
| 6 files | In `Split` with 7 | Fails: lower the count |
| One file | In `Split` | Fails: take the line out |
| No file | In `Split` | Fails: take the line out |

## Steps

### - [x] Step 1.1. The test (complexity 3)

Done: `b5b6c515d`. Then `da9a134c0` lowers the ceiling of `ProjectTree` to 1200, because `d36cf4669` made the class shorter.

Commit: `Adds a test that stops the growth of large classes`

File: `CMiX.Studio.Avalonia.Tests/ClassSizeTests.cs` (new). The rule is a pure function of names and sizes, so each case above is one row of a `[Theory]`.

Before: no test.

After:

```csharp
// A class has one job. A class over the limit is in the list until it is split. A line can only go down or leave.
// A new line or a higher ceiling needs a yes from the owner.
// Not found: a class in two folders that share a namespace, a file XOfT.cs that holds a part of X, and members that move
// to a base class or a static class with no job of its own.
private const int Limit = 300;

private static readonly (string Class, int Ceiling)[] Large =
[
    ("CMiX.Studio.Avalonia/Tree/ProjectTree", 1250),
    ("CMiX.UI/Controls/Curves/EditorCurve", 875),
    ("CMiX.Core/Engine/RenderStepProcessor", 825),
    ...
];

// The files of these classes count together. A new second file is no split: move a job into its own class.
private static readonly (string Class, int Files)[] Split =
[
    ("CMiX.Studio.Avalonia/Tree/ProjectTree", 7),
    ("CMiX.Studio.Avalonia/Tree/Nodes/TreeNode", 4),
    ("CMiX.Studio.Avalonia/Views/Tree/PanelTreeEntries", 2),
    ("CMiX.Studio.Avalonia/Shell/Networking/EngineList", 2),
    ("CMiX.Studio.Avalonia/Shell/Networking/EngineRow", 2),
];
```

The 24 classes, on commit `9ceaba641`. Measure them again on the day of the step, because other sessions change `ProjectTree` and `PrefabManager`.

| Class | Lines | Class | Lines |
|---|---|---|---|
| `ProjectTree` | 1185 | `SyncPeer` | 390 |
| `EditorCurve` | 861 | `ListBoxReorder` | 372 |
| `RenderStepProcessor` | 801 | `EditorRamp` | 370 |
| `PopupSession` | 655 | `PanelAreas` | 370 |
| `ListGroupedSearch` | 552 | `PanelAdd` | 370 |
| `EngineList` | 549 | `PanelFocusCycle` | 361 |
| `TreeNode` | 512 | `PrefabManager` | 347 |
| `EditorSteps` | 498 | `CurveEdit` | 333 |
| `PushPull` | 482 | `TreeMenus` | 316 |
| `PopupPressDrag` | 461 | `DragValue` | 315 |
| `NetworkStatus` | 430 | `PreviewReceiver` | 303 |
| `PanelTreeEntries` | 412 | `Card` | 302 |

The message of a failure says what to do:

```
EditorCurve has 890 lines, ceiling 875. Move a job into its own class, or stop and ask the owner. Do not raise the ceiling.
If your step does not change this class, another session does. Report it and change nothing.
```

Step 1.1 comes before step 1.2: the script stops for every session when it names a test that does not exist.

The tests also check that the scan finds more than 300 files, so a broken scan cannot pass.

Tests of the step: `ClassSizeTests`, `OneTypePerFileTests`, `TestNameTests`.

### - [x] Step 1.2. The rule in the documents and in the script (complexity 1)

Done: in `d36cf4669`, a commit of another session that took these three files by error. There is no commit with the message below.

Commit: `Says that a class is split by job and never into files`

Files: `ARCHITECTURE.md`, `build/select-tier1-tests.ps1`, `docs/parts.md`.

Before, in `ARCHITECTURE.md`:

```
- Tripwires. Stop and ask if the class does two jobs: a class over 200 lines or with more than 5 constructor
  parameters, a method over 30 lines or with more than 3 levels, more than 7 commands on one view model.
```

After:

```
- Tripwires. Stop and ask if the class does two jobs: a class over 200 lines or with more than 5 constructor
  parameters, a method over 30 lines or with more than 3 levels, more than 7 commands on one view model.
  Split a class by job into classes, never into files: all its files count as one (`ClassSizeTests`, limit 300).
```

Before, in `build/select-tier1-tests.ps1`:

```powershell
Code     = 'SizeLiteralTests', 'ColorLiteralTests', 'CaptionBindingTests', 'TestNameTests', 'XmlnsPrefixTests', 'StaticStateTests'
```

After:

```powershell
Code     = 'SizeLiteralTests', 'ColorLiteralTests', 'CaptionBindingTests', 'TestNameTests', 'XmlnsPrefixTests', 'StaticStateTests', 'ClassSizeTests'
```

So each step of each session runs the test. Tests of the step: run the script for one `.cs` file, and see `ClassSizeTests` in its answer.

`ARCHITECTURE.md` needs a yes of the owner. The go for this phase is that yes.

### - [x] Step 1.3. Remove the old warning (complexity 1)

Done: `e21dea634`.

Commit: `Removes the warning of growing files, which ClassSizeTests replaces`

File: `build/structure-signs.ps1`, sign 4. It warns only over 400 lines and only for 100 lines of growth in 14 days, and it counts one file at a time.
The other signs keep their numbers.

Before:

```powershell
        Get-GrowingFiles $files
```

After: the line and the functions that only it uses are gone.

Test of the step: run the script. It ends with no error, and prints the other signs as before.

## End of the phase

Only test code, a document and two scripts change. So the end needs `ClassSizeTests` and the tests that the script prints, and no full suite.

What the owner checks in the Studio: nothing. The proof is the test.

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No code of the application changes |
| 2 | Sync | No | Same |
| 3 | VL patches | No | Same |
| 4 | The engine in a show | No | Same |
| 5 | A new shared part | Yes | The test is a guard that all later work trusts |

Review: yes, the owner asked for it on 2026-12-31, on question 5. Go for this phase: given on 2026-12-31, after the review.

Verdict of the review: go with changes. The findings:

1. The next fix of the tree can fail the test, and the plan did not say what the session does then. Done: the comment and the message say it.
2. The lines that another session did not commit can fail a step. Done: the message says it.
3. The table let a wrong test pass. Done: five more rows, and a count in `Split`.
4. Ways to pass with no real split stay open. Done: the comment of the test names them. The last step of each phase looks for them.
