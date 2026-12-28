---
title: "Move the naming of prefabs out of ControlFactory"
kind: improvement
status: pending
created: 2026-12-28
summary: "ControlFactory creates controls and also keeps the cache of used names. It was step 1 of the cleanup table that left ARCHITECTURE.md."
---

## Why
`ControlFactory` does two jobs: it creates a control, and it finds a free name with its own cache (`_names`, `_namesAreStale`, `Track`, `UniqueName`, `NameControl`).
The step was in the cleanup table of `ARCHITECTURE.md`, which holds no list of work now.

## What to do
Move the cache and the search of a free name into a class of its own. Keep the names that the user sees. No name on the wire or in a patch changes. The owner approves the plan first.

## Where
`CMiX.Core/Factories/ControlFactory.cs`
