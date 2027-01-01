---
title: Split the enormous classes, phase 3, the project tree
status: done
created: 2026-12-31
summary: ProjectTree goes from 1194 lines in 7 files to one file of about 170 lines. Each job gets a class of its own. The tree does the same as today.
---

# Phase 3: the project tree

Overview: `2026-12-31-class-size.md`.

## Purpose

The operator at Dataland sees no change: the tree, its keys, its search and its drag do what they do today. After this phase, a change of the search
cannot break the drag by accident, because they are no longer in the same class.

## What is true today

Measured on commit `7f37a539d`. All the files were read.

- `ProjectTree` has 1194 lines, 7 files, 12 constructor parameters and 31 commands. All 7 files can read and write all its fields.
- The good parts exist already: `TreeSearch`, `TreeDragState`, `TreeDrop`, `TreeOpenState`, `TreeEdit`, `TreeAddCatalogue`. But their state is in `ProjectTree`.
- Three views name members of the tree with no check of the build: `PanelProjectTree`, `TextBoxSearchTree` and `PanelInspector`. The keys in `MainWindow` too.
- `RenameSelectedCommand` has no user in the Studio. Only tests and `RenameSelectedByKeyCommand` call it.

## The design

```
BEFORE
┌───────────────────────────────────────┐
│ ProjectTree, 1194 lines               │
│ rows, selection, inspector, search,   │
│ drag, drop, add, 31 commands          │
└───────────────────────────────────────┘

AFTER
ProjectTree, about 170 lines: the rows, and it connects the parts
├── Selection        the selected rows and the cursor
├── Inspector        the row that the inspector shows
├── Search           the text and the matches
├── SearchCursor     the cursor follows the matches
├── Drag             a drag runs, and where it can go
├── Drops            one drop, one undo step
├── Adds             one add, one undo step
├── ItemCommands     duplicate, group, rename, remove, move
├── OpenCommands     open and close rows
├── HideCommands     hide, show all
├── SearchCommands   the keys of the search
└── ViewCommands     add, menu, grab, reveal, inspect
```

- **The pattern is Extract Class.** `ProjectTree` stays the one object that the views get. It makes the parts and gives each part only what it needs.
- **A part never knows `ProjectTree`.** So the parts cannot grow together again.
- **`ProjectTree` keeps the order of an event that touches many parts**: when a row leaves the tree, first the selected rows, then the inspector, then
  the cursor, then the selected row. This order is in one method, as today.
- **The callers use the part**: `tree.Selection.SelectedNode`. Refused: `ProjectTree` keeps a copy of each member and passes the call on. No test
  would change, but it needs about 45 extra members and the changes of each property told two times.
- **The selection comes first, not the search.** The overview said the search first. But the search, the drag and the inspector all use the selection.

## Proof

A probe in a scratch copy of commit `7f37a539d`:

| Claim | Result |
|---|---|
| The four views build with the check of the build on | Passed, 0 errors |
| A wrong name in each of the four views | The build stops, four errors with file and line |
| `TreeSelection` in a class of its own | Builds. 266 lines |
| One command changes the callers | 69 test files and 10 files of the Studio. By hand after it: 14 lines and 5 event subscriptions |
| The tree does the same | 2226 tests of the tree, the inspector, the window and the preview passed. 1 failed, then passed 4 times |

The failed test is in `ProjectTreeAddGroupsTests`, the class of the open task `pd8b` (it reads a text outside the UI thread). The probe does not prove that the cause is the same.

The probe covers steps 3.1 and 3.2. The other sizes in this plan are estimates.

## Names

Every member keeps its name. Only the path changes: `tree.SearchText` becomes `tree.Search.SearchText`. So one search still finds everything.

| Name | Change | Reason |
|---|---|---|
| `TreeSelection` | New, `Tree` | The selected rows, the cursor and the target. A click moves both, so they are one job |
| `TreeInspector` | New, `Tree` | The inspected row, its Output, its Worn by |
| `TreeSearch` | Grows, 92 to about 180 lines | It holds the matches already. It gets the text |
| `TreeSearchCursor` | New, `Tree` | Next match, previous match, and the cursor stays on a shown row |
| `TreeDragState` | Grows, 75 to about 115 lines | It marks the rows already. It gets `IsDragging` |
| `TreeDropEdit`, `TreeAddEdit` | New, `Tree/Drop` and `Tree/Add` | The family of `TreeEdit`: one edit of the tree, one undo step |
| `TreeItemCommands`, `TreeOpenCommands`, `TreeHideCommands`, `TreeSearchCommands`, `TreeViewCommands` | New, `Tree/Commands` | The family of `ListCommands`, one class for what the commands act on |
| `TreeKeyRules` | New, `Tree/Commands` | `CanRunTreeKey`, the one condition of the keys. `...Rules` is the word for it |
| `RenameSelectedCommand` | Removed | No user in the Studio |

No name is in a patch, a preset or on the wire: `ProjectTree` is only in the Studio.

`TreeItemCommands` has 9 commands, and the advice of `ARCHITECTURE.md` is 7. `TreeSelection` has 266 lines, and the advice is 200. Each has one job, so each stays one class.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| The commands | `ListCommands` | New: they act on the target row of the tree, not on a list |
| The search | `TreeSearch` | Extend |
| The drag | `TreeDragState` | Extend |
| A drop, an add | `TreeEdit` | New, same family. The rules stay in `TreeDrop` and `TreeAddCatalogue` |
| The selection | `PrefabManager.SelectedItem` | New: the tree selects rows of many lists |

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The pattern is chosen in the overview |
| 2 | A library or a platform | No | The probe proves the check of the build |
| 3 | Published knowledge | No | No algorithm |
| 4 | The owner | Yes, done | "Sources" of the overview |

## Cases

These need the order of today. The step of the part finds the test of each row, and writes it when there is none.

| Case | Result |
|---|---|
| Select a row | The list tells `SelectedNode`, then the cursor goes to the row, then `TargetNode` changes |
| Select a row | The whole chain of parents is one undo step |
| A peer or a list selects a row | No new undo step. The view shows the row |
| Ctrl click on the only selected row | It stays selected |
| Shift click with no first row | A plain click |
| Remove the inspected row | The inspector shows the selected row, else the parent row |
| Undo removes the inspected row | The inspector shows the selected row after the undo |
| Remove the cursor row in a search | The cursor goes to the nearest match |
| Close a row over the cursor | The cursor goes to that row |
| Clear the search | The parents of the selected row and of the cursor open |
| A key of the tree in a drag | It does nothing, but Expand opens the row under the pointer |
| Start a drag in a search | It does not start |
| A block drop with one refused row | Every row goes back, and the selection too |
| Take back an add after another edit | It does nothing |
| Two views of the tree | The active view answers |

## Steps

Each step also lowers the ceiling and the file count of `ProjectTree` in `ClassSizeTests.cs`, and corrects its row in `docs/tree.md`.

### - [x] Step 3.1. The build checks the names in the views (complexity 1)

Commit: `Checks the bindings of the tree, the inspector and the main window in the build` (`7a54c0277`)

Files: `PanelProjectTree.axaml`, `TextBoxSearchTree.axaml`, `PanelInspector.axaml`, `MainWindow.axaml`.

```xml
<!-- Before -->
x:CompileBindings="False"
<!-- After -->
x:DataType="StudioTree:ProjectTree"
```

This comes first, so the build finds each binding that a later step forgets.

### - [x] Step 3.2. The selection (complexity 4)

Commit: `Moves the selection of the tree into TreeSelection` (`61bf417fd`)

Files by hand: `TreeSelection.cs` (new), `ProjectTree.Selection.cs` (goes), `ProjectTree.Cursor.cs`, `ProjectTree.cs`, `PanelProjectTree.axaml`,
`PreviewSelection.cs`, `TreeCursorFocus.cs`, `TreeEntryReveal.cs`. The command below changes the callers.

```csharp
// Before
if (tree.CursorNode is { } node)
tree.PropertyChanged += OnTreeChanged;
// After
if (tree.Selection.CursorNode is { } node)
tree.Selection.PropertyChanged += OnTreeChanged;
```

`ProjectTree` when a row leaves:

```csharp
void ITreeNodeOwner.NodeRemoved(TreeNode node)
{
    Selection.ForgetSelectedUnder(node);
    Inspector.LeaveRemoved(node);
    SearchCursor.LeaveRemoved(node);
    Selection.LeaveRemoved(node);
}
```

### - [x] Step 3.3. The inspector (complexity 3)

Commit: `Moves the inspected row of the tree into TreeInspector` (`4e794021f`)

Files by hand: `TreeInspector.cs` (new), `ProjectTree.Inspector.cs` (goes), `ProjectTree.Cursor.cs`, `ProjectTree.cs`, `PanelInspector.axaml`, `PanelSide.axaml`,
`ScrollBarLookTests.cs`. The data of `PanelInspector` becomes the part, so its own bindings stay as they are.

```xml
<!-- Before -->
<Areas:PanelInspector DataContext="{Binding Context.ProjectTree, ElementName=panelSide}" />
<!-- After -->
<Areas:PanelInspector DataContext="{Binding Context.ProjectTree.Inspector, ElementName=panelSide}" />
```

### - [x] Step 3.4. The search (complexity 4)

Commit: `Moves the search of the tree into TreeSearch and TreeSearchCursor` (`58b9046d0`)

Files by hand: `TreeSearch.cs`, `TreeSearchCursor.cs` (new), `ProjectTree.Search.cs` and `ProjectTree.Cursor.cs` (go), `ProjectTree.cs`, `PanelProjectTree.axaml`,
`TextBoxSearchTree.axaml`, `TreeHints.cs`.

```xml
<!-- Before -->
Text="{Binding SearchText, Mode=TwoWay}"
<!-- After -->
Text="{Binding Search.SearchText, Mode=TwoWay}"
```

### - [x] Step 3.5. The drag and the drop (complexity 3)

Commit: `Moves the drag and the drop of the tree into TreeDragState and TreeDropEdit` (`8cfd90fd6`)

Files by hand: `TreeDragState.cs`, `TreeDropEdit.cs` (new), `ProjectTree.Drag.cs` (goes), `ProjectTree.cs`, `TextBoxSearchTree.axaml`.

```csharp
// Before
tree.DropBlock(nodes, pressed, target, position);
// After
tree.Drops.DropBlock(nodes, pressed, target, position);
```

### - [x] Step 3.6. The add (complexity 2)

Commit: `Moves the add of the tree into TreeAddEdit` (`8f65ae21e`)

Files by hand: `TreeAddEdit.cs` (new), `ProjectTree.cs`, `TreeMenus.cs`.

```csharp
// Before
active.AddItemAndSelect(add, place, isHidden)
// After
active.Adds.AddItemAndSelect(add, place, isHidden)
```

### - [x] Step 3.7. The commands of the search and of the view (complexity 3)

Commit: `Moves the commands of the search and of the view into their own classes` (`eb52ad441`)

Files by hand: `TreeKeyRules.cs`, `TreeSearchCommands.cs`, `TreeViewCommands.cs` (new), `ProjectTree.Commands.cs`, `MainWindow.axaml`, `TextBoxSearchTree.axaml.cs`,
`TreeKeyInput.cs`, `PanelFocusCycle.cs`.

```xml
<!-- Before -->
<KeyBinding Command="{Binding ProjectTree.AddAtTargetCommand}" Gesture="{Binding Shortcuts[List.Add]}" />
<!-- After -->
<KeyBinding Command="{Binding ProjectTree.ViewCommands.AddAtTargetCommand}" Gesture="{Binding Shortcuts[List.Add]}" />
```

### - [x] Step 3.8. The commands of the items (complexity 3)

Commit: `Moves the commands of the items into their own classes` (`f67aad629`)

Files by hand: `TreeItemCommands.cs`, `TreeOpenCommands.cs`, `TreeHideCommands.cs` (new), `ProjectTree.Commands.cs` (goes), `ProjectTree.cs`, `MainWindow.axaml`,
`PanelProjectTree.axaml`, `TreeMenus.cs`.

`ProjectTree` is one file now. Its lines leave the two lists of `ClassSizeTests.cs`.

### - [x] Step 3.9. Compare and combine (complexity 2)

Commit: `Removes the rename command of the tree that no view uses` (`580315a55`)

- `RenameSelectedCommand` goes. Its 5 tests call `RenameSelectedByKeyCommand`, or the view.
- The pairs Duplicate and Group stay: the menu of a row runs with no focus in the tree, so it cannot have the condition of the keys.
- Read the new classes side by side, and report what is the same.

## The command of the steps

It changes the callers in the Studio and its tests. A part, its class and its members are the input. The compiler shows what it does not find:
a tree in a local with another name (`active`, `target`, `attached`).

```python
t = re.sub(r'nameof\(ProjectTree\.(%s)\)' % members, r'nameof(%s.\1)' % part_class, text)
t = re.sub(r'(?<![\w.])((?:\w+[!?]?\.)*(?:tree|Tree|ProjectTree)[!?]?)(\??)\.(%s)\b' % members, r'\1\2.%s.\3' % part, t)
```

It reads and writes bytes, so the files stay CRLF.

## Before the phase

- Another session must have no open change in the tree. Today there is none. Steps 3.2 to 3.8 change many test files, so no other session edits the tree meanwhile.
- Each step runs the tests of the tree in four parts at the same time. All four take about 80 seconds.

## End of the phase

Only the Studio changes. So one time at the end: the Studio suite and the UI suite. Then `build/structure-signs.ps1`.

What the owner looks at in the Studio:

- Click, Ctrl click and Shift click in the tree. Then move with the arrows, and press Enter.
- Search a word. Go to the next match with Enter, remove a match, then press Escape.
- Drag one row, then three rows. Undo.
- Add an item with Shift+A, then undo in the open menu.
- Inspect a layer, remove it, then undo. Look at the inspector.

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | The same edits write the same values in the same undo steps |
| 3 | VL patches | No | `ProjectTree` is only in the Studio |
| 4 | The engine in a show | No | The engine has no tree |
| 5 | A new shared part | No | The parts are for this one tree |

Five no. I advise no review.

## Answers of the owner, 2026-12-31

1. Go for this phase, with no review.
2. `TreeNode` (512 lines) and `PanelTreeEntries` (412 lines) get a card of their own, phase 3b, right after this one.
3. The names in the table "Names": yes.
