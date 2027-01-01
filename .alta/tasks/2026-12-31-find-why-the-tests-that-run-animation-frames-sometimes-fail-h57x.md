---
title: "Find why the tests that run animation frames sometimes fail"
kind: problem
status: pending
created: 2026-12-31
summary: "Two tests of the Preview failed one time each on 2026-12-31 in two test helpers that draw frames, and passed in 14 more runs. The cause is not known."
---

## Why
Two tests failed one time each on 2026-12-31, both in a run with several test classes at the same time:

- `PreviewPanTests.Cancel_TwoTimes_PutsTheViewOfThePressBack`: `PlatformNotSupportedException` in `AnimationFrames.RunLoop`.
- `FrameGuidesTests.Change_OfAnyValueThatShows_DrawsOneTime`: at its call of `InkFrame.Capture`, in `Show()`. The text of the error was not kept, so it can be another cause.

Each class passed in 14 more runs. The Preview itself did not fail.

## What to do
Not proved: a plain `[Fact]` that runs at the same time touches `Dispatcher.UIThread` while Avalonia changes the dispatcher between two tests. The new dispatcher then has no loop, and `PushFrame` throws. The task `pd8b` can have the same cause.

1. Show the cause with a test that makes such a dispatcher from another thread.
2. Correct the tests that touch the dispatcher outside the UI thread, not the helper.

## Where
`CMiX.Studio.Avalonia.Tests/Support/AnimationFrames.cs`, `InkFrame.Capture`, `CMiX.Studio.Avalonia.Tests/Views/Preview`
