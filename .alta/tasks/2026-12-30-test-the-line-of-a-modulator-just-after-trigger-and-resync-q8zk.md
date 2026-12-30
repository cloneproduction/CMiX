---
title: "Test the line of a modulator just after Trigger and Resync"
kind: problem
status: pending
created: 2026-12-30
summary: "A message that the engine sent before a Trigger or a Resync can arrive after it, and the line can take a wrong place for a short time."
---

## Why
`TimedModulatorBase.TakeStart` accepts each fresh message. A message is fresh for 0.5 s (`EngineMessages.MaximumAge`) and does not say if it is from before the Resync. By the code, the line can use the old place until the next message comes.

## What to do
Write the test first: a message from before the Resync, read after it. Repair only when the test shows a wrong line.

## Where
`CMiX.Core/Modulation/Modulators/Timed/TimedModulatorBase.cs`, `CurveModulator.cs`
