---
title: "Run the tests that read a UI text on the UI thread"
kind: problem
status: pending
created: 2026-12-31
summary: "A test of the Add panel groups runs outside the UI thread and reads a UI text, so it fails sometimes when the suites run together."
---

## Why
`ProjectTreeAddGroupsTests.GetAddGroups_TheTextureGroup_HoldsOneEntryPerCategoryThatOpensItsSources` failed one time on 2026-12-31 with `Call from invalid thread`, then passed three times. It is a `[Fact]`. It calls `UiText.Of`, which reads a property of the Application, and an Avalonia test can make that Application on another thread at the same time.

`ProjectTreeGroupsTests.GetAddGroups_ACompositionEntry_OffersALayerAndAddsItToTheComposition` failed one time on the same day with the same error in `UiText.Of`, then passed alone. `TreeAddCatalogueTests.Execute_ASceneFromASceneOrItsMosaic_GoesAboveThatScene` did the same on 2027-01-01.

In the run of the first failure, `SyncPeerTraceTests.Compaction_DuringAnAppend_CapturesAfterTheOwnMessageIsBack` failed one time (8, expected 0 to 7), then passed five times. Its cause is not known.

## What to do
Make each test that reads a UI text an `[AvaloniaFact]`, first in `ProjectTreeAddGroupsTests`, `ProjectTreeGroupsTests` and `TreeAddCatalogueTests`. Then look for the other `[Fact]` tests that call `GetAddGroups`.

## Where
`CMiX.Studio.Avalonia.Tests/Tree/Add/ProjectTreeAddGroupsTests.cs`, `CMiX.Studio.Avalonia.Tests/Tree/Nodes/ProjectTreeGroupsTests.cs`, `CMiX.UI/Language/UiText.cs` (GetTable)
