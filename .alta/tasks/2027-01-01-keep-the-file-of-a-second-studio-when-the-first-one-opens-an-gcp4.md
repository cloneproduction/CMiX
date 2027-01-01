---
title: "Keep the file of a second Studio when the first one opens another project"
kind: problem
status: pending
created: 2027-01-01
summary: "When a Studio opens a project, a second Studio in the same sync gets that project but keeps its own file name. Its next save writes the new project over its old file."
---

## Why
Found in the code by a review on 2027-01-01, not reproduced. Studio A opens a project and pushes it to the peers. Studio B receives the whole project, but nothing clears its `ProjectPath`: `ClearPath` has one caller, `SyncSetup.cs` 99 (Load from Engine). The next Ctrl+S of B writes the project of A over the old file of B, with no question.

## What to do
- Prove it first with a test: two Studios on the fake store, B has a file, A opens another project, B saves.
- Then decide with the owner what B does: no path and unsaved changes, as after Load from Engine, or a question at the save. A push of the same project (an edit, a reconnect) must not clear the path of B.

## Where
`CMiX.Studio.Avalonia/Shell/Persistence/ProjectFile.cs`, `CMiX.Studio.Avalonia/Shell/Networking/SyncSetup.cs`, and the place that applies a received snapshot in `CMiX.Foundation/Networking`.
