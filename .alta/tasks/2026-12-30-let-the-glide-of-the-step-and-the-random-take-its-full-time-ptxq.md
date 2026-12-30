---
title: "Let the glide of the Step and the Random take its full time"
kind: problem
status: pending
created: 2026-12-30
summary: "With Easing on, the glide of a Step of 4 Seconds ends after 1.33 s. The Filter node adds the time of one frame each time it is computed, so its speed depends on the number of calls in a frame."
---

## Why
Live check of 2026-12-30: a Step with 4 Seconds and a Linear Easing, assigned to Uniform Scale. In five steps of different heights, the value reached its bar at phase 0.30 to 0.33, never at 1.
The input `Filter Time` is right: it comes from `Length` of `CurvePlayhead`, which is 4 s here.
The node `Filter` of vvvv (category Animation, in the patch `Easing`) adds the time of one frame to its own time at each call. This was read in the VL.CoreLib package of 2021, not in the version that runs. A glide of one third points to three calls in a frame. The calls were not counted.
The Random uses the same `Easing`, so it probably has the same fault. It was not measured. `ClockLFO` reads a clock and does not have this fault.

## What to do
1. Count the calls of `Easing` in one frame, with one value and with two values on the same Step.
2. Then choose: compute a modulator one time in a frame, or give the glide its place from the clock, as `ClockLFO` does. In `CurvePlayhead`, `Phase` is this place already.
3. Measure the glide again, for the Step and the Random, in Beats and in Seconds.

## Where
The patches `Easing`, `StepModulator`, `RandomModulator` and `ModulatorOutputValue` in `CMiX.Engine/CMiX_ENGINE.Definitions.vl`. The owner patches.
