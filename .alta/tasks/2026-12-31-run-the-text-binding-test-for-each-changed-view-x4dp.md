---
title: "Run the text binding test for each changed view"
kind: gap
status: pending
created: 2026-12-31
summary: "The script that picks the tests of a step does not print TextBindingTests for a changed view, so a text binding that is not allowed gets into a commit."
---

## Why
Commit 4f52adbdd added a text binding to `ToolbarPreview.axaml`. `TextBindingTests` failed on it, but `build/select-tier1-tests.ps1 -Files CMiX.Studio.Avalonia/Views/Preview/ToolbarPreview.axaml` does not print that test. The failure showed only in the next step, by chance.

## What to do
Add `TextBindingTests` to the tests of a view (`$testsOfRule.View`). It runs in less than one second.

## Where
`build/select-tier1-tests.ps1`
