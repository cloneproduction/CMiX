---
title: "Pick one time only while Enter is held after an Add popup closed"
kind: problem
status: pending
created: 2026-12-28
summary: "A held Enter in Add Filter adds the filter several times, because the button gets the focus back and the key repeats open the popup again."
---

## Why
A pick with Enter closes the Add Filter popup of a card and gives the focus back to the button. The repeats of the held key then press the button and pick again. In a test, five key downs of Enter gave three filters.

In the project tree, the repeats run "open" on the cursor row. Nothing is added, but the selection can move to the cursor row when a toggle hides the new item.

This was there before the new Add menu. The menu of the tree already adds one time only (commit a04e77271).

## What to do
After a pick by Enter closes a popup, ignore Enter until it is released. Put the rule in the shared part that closes the popup, not in each button. Test it with the Add Filter button and with the tree.

## Where
- `CMiX.UI/Controls/Pickers/ListGroupedSearchKeys.cs` (the rule inside the open list)
- `CMiX.Studio.Avalonia/Views/Modulation/ListCardModifier.axaml.cs` (the Add Filter button)
- `CMiX.Studio.Avalonia/Views/Tree/Input/TreeMenus.cs` (the menu of the tree)
