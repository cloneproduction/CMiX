---
title: "Separate the commands of PrefabManager from its list logic"
kind: improvement
status: pending
created: 2026-12-28
summary: "PrefabManager holds the commands for XAML and the logic of the list in one class. It was step 2 of the cleanup table that left ARCHITECTURE.md."
---

## Why
`PrefabManager` holds the commands for XAML, the undo steps, the send and the receive in one class.
The step was in the cleanup table of `ARCHITECTURE.md`, which holds no list of work now.

## What to do
Make a plan first: the VL patches use `PrefabManager`, `SelectedItem` and `ManagerData` by name, so these names stay. Check that the plan does not start the parked split of the domain objects.

## Where
`CMiX.Core/Prefabs/Managers/PrefabManager.cs`
