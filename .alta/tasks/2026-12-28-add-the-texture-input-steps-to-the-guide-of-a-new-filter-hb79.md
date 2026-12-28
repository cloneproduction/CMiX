---
title: "Add the texture input steps to the guide of a new filter"
kind: gap
status: pending
created: 2026-12-28
summary: "The guide of a new filter does not name the role table and the two test classes with fixed counts that a filter with a texture input must change."
---

## Why
A trial filter with one texture input followed the guide. Three tests failed on the count 11: `TextureFilterBaseTests` (one) and `SelectorTextureTests` (two). `SelectorTextureTests` also fails when the filter has no line in `TextureRoles`. "A new filter" in `docs/DEVELOPMENT.md` names none of them.

## What to do
Add them to the list "Add the filter by hand to these lists", or remove the fixed counts from the tests.

## Where
- `docs/DEVELOPMENT.md`, section "A new filter"
- `CMiX.Core.Tests/Texturing/Filters/TextureFilterBaseTests.cs`
- `CMiX.Studio.Avalonia.Tests/Views/Texturing/SelectorTextureTests.cs`
- `CMiX.Studio.Avalonia/Tree/Nodes/TextureRoles.cs`
