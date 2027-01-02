---
title: "Keep a value that is out of the range of its slider when its card shows"
kind: problem
status: pending
created: 2027-01-01
summary: "A value outside the range of its slider is changed in the project when the inspector shows it, with no action of the user."
---

## Why
`SliderCMiX` is a `Slider` of Avalonia, which puts its value on the limit of its range. The two way binding then writes this limit into the project, although the user only looked at the item.
Seen in the tests of commit 34d66ebe0: a value of -1000 on a slider from 0 became 0 in the project. A new card does not write when the limit equals the default value of the slider (0). A card that is used again writes this 0 too.
A value inside its range never changes: the ranges are fixed for each type, not for each item.
Not checked: how a real project gets such a value (an old file, another Studio, a range that became smaller), and if an undo step or a message comes with the write.

## What to do
1. Find if a real project can hold a value outside the range.
2. If yes, decide with the owner: keep the value until the user changes it, or correct it one time when the file is read.
3. Add a test: to show a card never changes the project.

## Where
`CMiX.UI/Controls/Number/SliderCMiX.cs`, `CMiX.Studio.Avalonia/Views/Modulation/Editors`, `ReusedCardTests.cs` (the comment about the limits).
