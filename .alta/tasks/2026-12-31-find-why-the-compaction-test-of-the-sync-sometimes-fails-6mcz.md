---
title: "Find why the compaction test of the sync sometimes fails"
kind: problem
status: pending
created: 2026-12-31
summary: "SyncPeerTraceTests.Compaction_DuringAnAppend failed once in a full Core run and then passed 5 times. The cause is not known, so it can be a real fault of the sync that shows only sometimes."
---

## Why
On 2026-12-31, at commit `d36cf4669`, a full run of the Core suite gave 5875 passed and 1 failed: `SyncPeerTraceTests.Compaction_DuringAnAppend_CapturesAfterTheOwnMessageIsBack`. The test then passed 5 times alone. The session "Panel keys plan and tree fixes" (01a2ba4b) saw it and did not find the cause. The text of the failure was not kept.

## What to do
- Read the test and `SnapshotCompactor`. Say what order of events the test needs.
- Run the test many times, also while the full suite runs, and keep the text of the failure.
- When the order can be wrong in the sync, correct the sync, with a test. When only the test waits too short, correct the test.

## Where
`CMiX.Core.Tests/Networking/SyncPeerTraceTests.cs:239`, `CMiX.Foundation/Networking/Sync/Workers/SnapshotCompactor.cs`
