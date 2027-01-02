---
title: "Repair a gap of the sync in one place"
kind: improvement
status: pending
created: 2027-01-02
summary: "Two classes repair a gap of the stream today, and a flag keeps them apart. One place that decides makes the sync simpler to read. It needs its own plan."
---

## Why

- `StreamFollower.RepairGapAsync` and `PushPull.RejoinLockedAsync` both decide what a peer does after a trim of the stream. The flag `SyncRun.IsRecovering` tells the store check that the follower repairs.
- The plan `2027-01-02-networking-folders` left this out ("Not now", finding 3). The owner agreed on 2027-01-02 that it is a later plan.
- It changes what a peer does after an outage, so its risk is the highest of the sync.

## What to do

- Wait for the tasks `6mcz` and `ktds`: two tests of these paths fail sometimes, and the plan needs tests that it can trust.
- Write a plan (skill `cmix-plan`) with a review: the loops see (the follower, the store check), and one place decides.
- Remove `SyncRun.IsRecovering` when one place decides.

## Where

- `CMiX.Foundation/Networking/Sync/Workers/StreamFollower.cs`
- `CMiX.Foundation/Networking/Sync/PushPull.cs`
- `CMiX.Foundation/Networking/Sync/SyncRun.cs`
- `CMiX.Foundation/Networking/Sync/Workers/StoreCheck.cs`
