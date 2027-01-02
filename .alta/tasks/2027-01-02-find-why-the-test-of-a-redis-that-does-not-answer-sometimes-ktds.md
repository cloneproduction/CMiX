---
title: "Find why the test of a Redis that does not answer sometimes fails"
kind: problem
status: pending
created: 2027-01-02
summary: "NetworkStatusTests.Facts_WhenRedisDoesNotAnswer_ShowTheWaitAndNoNumber failed in a full run and passed alone on the same build. A test that depends on the load hides real faults."
---

## Why
On 2027-01-02, at commit `6dacd2515`, the Studio tests outside `Views` ran with three other test hosts. 3373 passed and 1 failed:

- `NetworkStatusTests.Facts_WhenRedisDoesNotAnswer_ShowTheWaitAndNoNumber`, line 411, the `AssertNoProblem` after the reconnect.
- `Assert.Empty() Failure: Collection was not empty. Collection: ["1 late: DL-WALL-01"]`.

The same test passed alone, one time, on the same build.

## What to do
- Find why an engine can count as late directly after a reconnect. Say if it is the clock of the test or a fault that the operator can see.
- Correct the cause. Then run the test many times under load.

## Where
`CMiX.Studio.Avalonia.Tests/Shell/Networking/NetworkStatusTests.cs`, and the code that gives the "late" text.
