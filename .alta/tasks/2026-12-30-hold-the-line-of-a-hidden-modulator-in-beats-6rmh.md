---
title: "Hold the line of a hidden modulator in Beats"
kind: problem
status: pending
created: 2026-12-30
summary: "The engine skips a hidden modulator, so its value stands still. By the code, its line in the Studio still moves with the beat."
---

## Why
`UpdateOrderProcessor.Refresh` takes only the prefabs that are not hidden, so the engine does not update a hidden modulator. In Beats, the line of the Studio follows `BeatAnimations` and does not read the message `playhead`.
The live check of 2026-12-30 showed that the value stands still. The line in the Studio is read from the code only.

## What to do
Hide an LFO in Beats and look at its line. Then decide with the owner: hold the line, or let the engine update a hidden modulator.

## Where
`CMiX.Core/Engine/UpdateOrderProcessor.cs`, `CMiX.Core/Modulation/Modulators/Timed`
