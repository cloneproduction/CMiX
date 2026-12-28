---
title: "Make Copy and Paste work for a value inside a popup"
kind: problem
status: pending
created: 2026-12-28
summary: "Copy in the value menu of an editor inside a popup does nothing, because the popup closes before Copy runs. Paste has probably the same problem."
---

## Why

Seen in the step that added `ClipboardText` (commit `87925a580`), with a clipboard that works: the popup closes first, so the editor has left its window when Copy runs, and nothing is copied. A popup with `ClosesOnClick="False"` does not have the problem. Paste was not tested.

## What to do

- Write a test that copies and pastes a value of an editor inside a popup.
- Find why the click in the value menu closes the popup that holds the editor, and fix it there.

## Where

- `CMiX.UI/Values/ValueMenu.cs`
- `CMiX.UI/Values/ClipboardText.cs`, `WindowOf`
- `CMiX.UI/Popups`
