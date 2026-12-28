---
title: "Remove the old list view of the layers, which no screen opens"
kind: improvement
status: pending
created: 2026-12-28
summary: "ListComposable is used only by its tests. Each change of the inspector must still keep it working."
---

## Why
A search of `ListComposable` in the `.cs` and `.axaml` files of the Studio finds only the view itself and `ToolbarComposable.axaml`, which looks for it as its parent. No window or panel opens it. Eight test files use it or name it.

## What to do
Confirm with the owner that the view is not needed. Move the tests that check a living part (`EntryComposable`, `SettingsComposable`, the entry menu) to a view that the Studio shows. Then remove `ListComposable`, and `ToolbarComposable` when nothing else uses it.

## Where
`CMiX.Studio.Avalonia/Views/Compositing/ListComposable.axaml`, `ToolbarComposable.axaml`, and the tests that name them.
