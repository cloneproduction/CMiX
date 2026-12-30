---
title: "Test two cases where the line of a modulator can differ from the engine"
kind: problem
status: pending
created: 2026-12-30
summary: "By the code, the line of a hidden modulator in Beats still moves, and the line can take an old place just after a Trigger or a Resync. No test shows it yet."
---

## Why
**A hidden modulator in Beats.** `UpdateOrderProcessor.Refresh` takes only the prefabs that are not hidden, so the engine does not update a hidden modulator. In Beats, the line of the Studio follows `BeatAnimations` and does not read the message `playhead`.
The live check of 2026-12-30 showed that the value stands still. The line in the Studio is read from the code only.

**Just after a Trigger or a Resync.** `TimedModulatorBase.TakeStart` accepts each fresh message. A message is fresh for 0.5 s (`EngineMessages.MaximumAge`) and does not say if it is from before the Resync. By the code, the line can use the old place until the next message comes.

## What to do
1. Hide an LFO in Beats and look at its line. Then decide with the owner: hold the line, or let the engine update a hidden modulator.
2. Write a test: a message from before the Resync, read after it. Repair only when the test shows a wrong line.

## Where
`CMiX.Core/Engine/UpdateOrderProcessor.cs`, `CMiX.Core/Modulation/Modulators/Timed`
