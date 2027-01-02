---
title: "Give the entry of a new scene no error during a drag in the tree"
kind: problem
status: pending
created: 2027-01-02
summary: "A drag in the tree that shows a new scene gives InvalidCastException from TreeNewScene to TreeNode. CMiX catches it, but it comes again and again during the drag."
---

## Why
In the real-window run of 2027-01-02, the drag scene gave 6, 2 and 28 times `InvalidCastException: Unable to cast object of type 'TreeNewScene' to type 'TreeNode'`, on three paths. Each one starts at `TreeEntryControls.ShowEntry:137`, where the entry gets a `TreeNewScene` as its `DataContext`. CMiX or Avalonia catches the error. The effect for the user is not known.

## What to do
Find the binding that expects a `TreeNode` (first candidate: `CMiX.Studio.Avalonia/Views/Tree/TogglesRow.axaml:9`, the only part of the tree that is compiled for a `TreeNode`). Make it accept an entry with no node. Add a test that drags an item to a place where a new scene shows, and expects no error.

## Where
- `CMiX.Studio.Avalonia/Views/Tree/TreeEntryControls.cs:137`
- `CMiX.Studio.Avalonia/Views/Tree/EntryTree.axaml` and its parts
- `CMiX.Studio.Avalonia/Tree/Drag/TreeNewScene.cs`
