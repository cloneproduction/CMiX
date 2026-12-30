---
title: "Show the value of the engine in sliders, whole numbers and toggles"
kind: gap
status: pending
created: 2026-12-30
summary: "Only a modulated number field shows the value that the engine plays. A slider, a whole number and a toggle show the stored value."
---

## Why
`ModulatorOutputReader.FloatOf` has one user: `DragValueModulatable`. A value with another control stands still in the Studio while the engine moves it.

## What to do
Say first how Bitwig shows it, then propose a look for each control. The outputs of the engine are on Redis already (`docs/sync.md`, The outputs of the modulators).

## Where
`CMiX.Studio.Avalonia/Views/Modulation/Editors`, `CMiX.Core/Modulation/Modulators/ModulatorOutputReader.cs`
