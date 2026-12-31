---
title: "Let the Random modulator give unrelated values from cycle to cycle"
kind: problem
status: pending
created: 2026-12-31
summary: "The Random modulator adds the same amount to its value at each cycle and wraps at the end of the range. One value looks like a repeated up and down, not like a random one."
---

## Why

Measured on 2026-12-31 on Redis (Easing Linear, 4 Seconds, 30 values). Each value adds a fixed amount at each cycle, modulo the range of 5.61:

- value 1: 2.893, 0.213, 3.144, 0.465: always +2.93
- value 2: -1.007, 0.639, 2.286, -1.679: always +1.65
- value 8: -1.070, 1.744, -1.052, 1.763: always +2.82, so it goes up and down between two places

The seed of `RandomSpread` is `Seed + Cycle`. The likely cause is that the generator gives related numbers for seeds that follow each other. The code of the generator was not read.

The glide repair of task `ptxq` did not cause it: the patch computes the seed as before.

## What to do

- Mix `Seed` and `Cycle` into one number that is far from the number of the next cycle (a hash), before `RandomSpread`.Seed.
- Keep it the same on each engine for the same seed and cycle.
- Measure again: the difference from cycle to cycle must not be constant.
- The random values of the saved projects change. Ask the owner first.

## Where

`CMiX.Engine/CMiX_ENGINE.Definitions.vl`, patch `RandomModulator`, the node `+` between `Seed`, `CurvePlayhead`.Cycle and `RandomSpread`. The owner patches it.
