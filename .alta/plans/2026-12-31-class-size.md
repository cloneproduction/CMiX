---
title: Split the enormous classes by job
status: in-progress
created: 2026-12-31
summary: A test stops the growth of large classes. Then the 12 classes over 400 lines are split into classes with one job each, one phase at a time. The user sees no change.
---

# Split the enormous classes by job

Task: `r462`, which started with `PrefabManager` only.

## Purpose

The operator at Dataland sees no change. The plan is for the show after this one: a fault is found and fixed faster when each class has one job.
Today a change of the search of the tree and a change of its drag are in the same class of about 1200 lines.

## What is true today

Measured on commit `9ceaba641`, in Core, Foundation, UI and Studio. All the files of a class count together.

| Lines | Classes |
|---|---|
| Over 200 | 54 |
| Over 300 | 24 |
| Over 400 | 12 |

`ARCHITECTURE.md` says already: one job per class, stop and ask at 200 lines. No test checks it. Four classes are also split into several files by hand
with no gain, because the compiler joins them again: `ProjectTree` (7 files), `TreeNode` (4), `EngineList` (2), `PanelTreeEntries` (2). `EngineRow` (2) is smaller, with the same fault.

## The hard decisions

1. **Split by job, never by size.** A phase first names the jobs of the class. A class with one job stays, and its line in the test says why.
2. **A second file of a class is no split.** The test counts all the files together, and refuses a new second file. `X.axaml` with `X.axaml.cs` is allowed.
3. **The pattern for commands:** the view calls a command class in the Studio. The command class calls an edit class in Core. The edit class asks the
   list for its rules, and makes the undo step. The rules stay in the domain object.
4. **The parked split** opens for the lists only (`PrefabManager`). `Blur` and the other controls stay as they are.
5. **No name of a patch, a preset or the wire changes.** `PrefabManager`, `SelectedItem` and `ManagerData` stay.
6. **No behavior changes in a split.** A fault that a phase finds becomes a task.
7. **Split first, then combine.** The last step of each phase from 2 to 8 compares the new classes, and combines or removes what is the same.
   Two uses stay as they are. The third use makes a shared part (skill `cmix-rename`). A copy that only passes a call on goes at once.

```
┌──────────────────────┐
│ Button "Remove"      │  view
└──────────┬───────────┘
           ▼
┌──────────────────────┐
│ ListCommands         │  Studio: can it run, run it
└──────────┬───────────┘
           ▼
┌──────────────────────┐
│ ListEdits            │  Core: one undo step
└──────────┬───────────┘
           ▼
┌──────────────────────┐
│ PrefabManager        │  Core: items, selection, rules
└──────────────────────┘
```

## The phases

| # | Phase | Result | Status |
|---|---|---|---|
| 1 | The rule and its test | No class grows over the limit from this day | done, 2026-12-31: `2026-12-31-class-size-phase-1.md` |
| 2 | The commands of a list | `ListCommands` in the Studio. No command in `PrefabManager` | done, 2026-12-31: `2026-12-31-class-size-phase-2.md` |
| 3 | The project tree | `ProjectTree` is one file under 300 lines | done, 2026-12-31: `2026-12-31-class-size-phase-3.md` |
| 3b | The rows of the tree | `TreeNode` (512) and `PanelTreeEntries` (412) are one file each, under 300 lines | done, 2027-01-01: `2026-12-31-class-size-phase-3b.md` |
| 4 | The edits of a list | `ListEdits` in Core. `PrefabManager` holds the items, the selection, the rules, the save and the receive | done, 2027-01-01: `2026-12-31-class-size-phase-4.md` |
| 5 | The render list | `RenderStepProcessor` (801) | later |
| 6 | The graph editors | `EditorCurve` (861), `EditorSteps` (498) | later |
| 7 | The popups | `PopupSession` (655), `ListGroupedSearch` (552), `PopupPressDrag` (461) | later |
| 8 | The network | `EngineList` (549), `EngineRow` (272), `NetworkStatus` (430), `PushPull` (482) | later |
| 9 | The copies outside the phases | Reset All, and Multiply with Divide | later |

After each phase the Studio works, and you can stop the plan there.

The jobs below come from the member lists of the classes. Each phase reads the full class before it writes its steps.

- **Phase 2.** `ListCommands`, then the bindings of the views, then the commands leave Core.
- **Phase 3.** The owner said on 2026-12-31 that `ProjectTree` is far too big, so it comes before the edits of the lists. Five jobs: the selection,
  the search, the drag, the inspector, the commands. One class per step, the search first. The commands become a few classes, by what they act on.
  In `TreeNode`: the children, the look, the visibility. `ProjectTree` keeps the roots and connects the parts.
- **Phase 4.** `ListEdits` with add, duplicate, move and remove. Then the callers in Core and the Studio. Then the tests: 239 test files name the lists.
  They change by one command, in one step.
- **Phase 5.** Two jobs: watch the changes of the project, and build the list. One new class builds, with the same tests.
- **Phase 6.** Jobs of an editor: draw, take the pointer, take the keys. Compare the two editors first, and share only what is the same.
- **Phase 7.** `PopupSession`: the place, and the follow of an open popup. `ListGroupedSearch`: the entries, the search, the highlight.
  `PopupPressDrag`: the press, and the pick of an entry.
- **Phase 8.** `NetworkStatus`: the facts, the problems, the engines. `EngineList`: the readings, and the state of an engine.
  `PushPull` seems to have one job. The phase reads it, and says split or stay.
- **Phase 9.** `ResetAll` is in five classes: `FloatRange`, `Integer2`, `Vector2`, `Vector3`, `ColorCurves`. Multiply and Divide are in two:
  `MasterBeat` and `TimedModulatorBase`. Read each one first. Combine only what is the same.

What the last step of a phase compares. These come from the names of the members, so the phase proves each one:

| Phase | Compare |
|---|---|
| 3 | Three pairs of commands, as `DuplicateItem` and `DuplicateItemByKey`. The second one adds the condition of the keys. The removed toolbar took the other pairs away |
| 4 | The edits of the tree, `ListEdit` and `PrefabManager`: three layers become two |
| 6 | The drag start, the key hints, the presets and the paste of the two editors. `EditorGraphBase` is their base class already |

## The gates of the later phases

Each phase answers them again from the code of its day.

| Phase | Research | Review | Reason |
|---|---|---|---|
| 2 | No | No | The sources below answer it. A wrong binding is found by its test |
| 3 | No | No | The Studio only, with 48 test files |
| 4 | No | No | The patches use only `SelectedItem` and `ManagerData`, and these stay. A trial of the whole phase passed the Core and Studio tests |
| 5 | No | Yes, question 4 | The class gives the render list to the engine in a show |
| 6 | No | Yes, question 5 | Shared controls of CMiX.UI |
| 7 | No | Yes, question 5 | Shared popups of CMiX.UI |
| 8 | No | Yes, question 2, if `PushPull` changes | It decides what a peer gets after an outage |
| 9 | No | Yes, question 5 | Value classes of CMiX.Foundation |

## Not now

- The 12 classes from 300 to 400 lines, except `PrefabManager`: they stay in the list of the test, and cannot grow. A step that changes one can split it.
- The number of commands and of constructor parameters (`Main` has 20): the rule stays in `ARCHITECTURE.md`, with no test. The splits change these
  numbers first.
- `CMiX.Hap` and `CMiX.UI.Gallery`: another product, and a tool with no user.
- The split of `Blur` and the other controls: it stays parked. Microsoft allows a view to bind directly to a model.

## Before each phase

Other sessions share this checkout. A phase starts only when no other session has open changes in its classes.

## Sources

| Source | What it says | What it changes here |
|---|---|---|
| [MVVM, Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/maui/mvvm) | The model does not know the view model. A view can also bind directly to a model | Phase 2. The other controls stay |
| [Operators, copy of the Blender wiki](https://julianeisel.github.io/wiki.blender.org-dump/wiki/Source/Interface/Operators.html) | An operator calls high-level functions and holds no business logic. The copy can be old: the official page refused the request | Decision 3 |
| [Extract Class](https://refactoring.guru/extract-class) | A class that does the work of two becomes two. Too much of it is a fault | Decision 1 |
| [Anemic Domain Model, Fowler](https://www.martinfowler.com/bliki/AnemicDomainModel.html) | The rules stay in the domain object | Decision 3: `ListEdits` holds no rule |
| [Partial classes, Microsoft](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/partial-classes-and-methods) | The compiler joins all the parts into one class | Decision 2 |
| [ArchUnit, FreezingArchRule](https://www.archunit.org/userguide/html/000_Index.html) | Keep the known faults in a list, report the new ones, shorten the list after a fix | Phase 1 |

## What we learned

- Phase 1: a class that gets shorter also fails the test. The commit that makes it shorter lowers the ceiling too.
- Phase 1: another session can commit an edit that waits in the shared checkout. Edit and test in the scratch copy, then copy and commit in one command.
- Phase 2: a view test compares a command of a list with `ViewListCommands.Of(list, action)`, in the `Support` folder of the Studio tests.
- Phase 2: `ArchitectureNamesTests` accepts only names of the code in `docs/parts.md`: `ListCommandExtension`, not the XAML word `ListCommand`.
- Phase 3: the rename script also changes text in strings, as the shortcut id `Tree.ShowAll`. Read its diff and put these back.
- Phase 3: a test run that hangs can still print "Passed!" with too few tests. Compare the count with the last run.
- Phase 3: a part that commands listen to raises an internal event after `PropertyChanged`, so the commands still refresh last.
- Phase 3b: a handler for each row is made one time, in a field. `+= OnChanged` makes a new one at each rebuild, and the tree got slower.
- Phase 3b: a median near 30 ms can jump with the moment of the memory cleaning. Measure also with `DOTNET_GCgen0size=0x10000000` before you blame the code.
- Phase 3b: a copy of the commit (`git archive HEAD`) builds and tests while other sessions have open edits in the repo.
- Phase 4: the compiler finds the callers better than a search. Mark the old methods as obsolete, build, and let a script change each place that the build log names.
- Phase 4: `ProjectMeasureTests` takes 5 minutes for one run, so 12 runs take one hour. Plan that time before the step.
- Phase 4: the Core and Studio suites in four parts, three at one time, take 5.5 minutes. A run of the Studio suite counts 24 tests more than `--list-tests`.

## Questions for the owner

1. Answered on 2026-12-31, yes: the test enforces 300 lines. The advice "stop and ask at 200" stays.
2. Answered on 2026-12-31: `ListCommands`, yes. Before phase 4: the name `ListEdits`. Advice: yes. "List" is the word of `ARCHITECTURE.md` for a `PrefabManager`. The Studio has a static class
   `ListEdit` already, which the tree and the entry menu use. Phase 4 merges it into `ListEdits`, so the two names do not stay side by side.
3. Answered on 2026-12-31, yes: the parked split opens for the lists only.
