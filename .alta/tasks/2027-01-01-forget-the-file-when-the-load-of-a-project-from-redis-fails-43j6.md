---
title: "Forget the file when the load of a project from Redis fails halfway"
kind: problem
status: pending
created: 2027-01-01
summary: "Load from Engine empties the project, then loads the one of Redis. When that load throws, a half project keeps the old file name, and the next save writes it over the old file."
---

## Why

- `Project.ApplySnapshot` (`CMiX.Core/Compositing/Project.cs:95`) clears the compositions first, then calls `FromModel`. When `FromModel` throws, the project is half loaded.
- `MessageApplier.ApplySnapshot` (`CMiX.Foundation/Networking/Sync/MessageApplier.cs:148`) raises `SnapshotApplied` only after the load. So `SyncSetup.Pull` does not see the failed load, and it does not call `ClearPath`.
- The project then keeps the path of the old file, and the next save writes the half project over it.
- It was found by reading the code at `36aef6004`. No test shows it yet. That commit corrected the case of a pull that fails after the snapshot.

## What to do

- First write a test: a pull whose load throws halfway. It must show that the path stays.
- Then let the project lose its path when the load started, not only when it ended. A pull that fails before the load keeps the path, because the project did not change.
- Look at the same load from another place: a snapshot that arrives while the Studio is joined, and the rejoin after a gap.

## Where

- `CMiX.Studio.Avalonia/Shell/Networking/SyncSetup.cs`
- `CMiX.Foundation/Networking/Sync/MessageApplier.cs`
- `CMiX.Studio.Avalonia.Tests`, the tests of `SyncSetup`
