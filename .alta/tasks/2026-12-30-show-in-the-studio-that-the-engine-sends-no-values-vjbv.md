---
title: "Show in the Studio that the engine sends no values"
kind: gap
status: pending
created: 2026-12-30
summary: "When the engine stops, the lines and the beat go on with the clock of the Studio, and nothing says it."
---

## Why
On 2026-12-30 vvvv stood still and the lines went on. The user could not see it in a modulator.

## What to do
Look first at what the Network panel shows of an engine that stands still. Then make a UX proposal for the modulators and the tempo. The owner decides.

## Where
`CMiX.Core/Tempo/MasterBeatReader.cs`, `CMiX.Studio.Avalonia/Tempo`, `CMiX.Studio.Avalonia/Views/Modulation`
