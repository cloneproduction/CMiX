---
title: "Find why two tests of the start page sometimes fail"
kind: problem
status: pending
created: 2027-01-01
summary: "ProjectsFolderTests.IsReading_ANewFolder and CardProjectPinTests.Click_ThePinTwoTimes_LogsNoBindingError failed one time each on 2027-01-01 and passed in the runs after it. The cause is not known."
---

## Why

- `ProjectsFolderTests.IsReading_ANewFolder_IsTrueAtTheFirstChangeAndFalseAtTheLast` failed one time in a run of 81 tests (the working tree of step 7.4 of the popups, before `4529892ec`). Then it passed in all the later runs. The message was not kept.
- `CardProjectPinTests.Click_ThePinTwoTimes_LogsNoBindingError` failed one time in the shell part of the Studio suite, on a clean copy of `49da8ade9`, with three suites at the same time. `Assert.Empty` found at least five entries "An error occurred binding {Property} to {Expression}". It then passed in six runs, one of them the same part of 591 tests.
- The tests use no code of the popups that the phase changed.

## What to do

- Make the message of the pin test show the property, the expression and the source of each entry. xUnit cuts the text now.
- Find out if the entries come from the card, or from another view that is alive while `Logger.Sink` is replaced. The task `k8f8` has the same symptom in the network toolbar.
- Run the two tests many times under load, and correct the cause.

## Where

- `CMiX.Studio.Avalonia.Tests/Views/Shell/Projects/CardProjectPinTests.cs`
- `CMiX.Studio.Avalonia.Tests/Shell/Projects/ProjectsFolderTests.cs`
- `CMiX.Studio.Avalonia.Tests/Support/RecordingLogSink.cs`

## State on 2027-01-01

- `ProjectsFolderTests.IsReading_ANewFolder...` is corrected in `484a68d20`: a read that had already ended gave its result before the caller returned.
- `CardProjectPinTests.Click_ThePinTwoTimes_LogsNoBindingError` is open. It did not fail in about 2,270 rounds, so the cause is not known. Its message names the view since `8081ce024`: read it at the next failure.
- `ContextMenuProjectTests.RightClick_AnotherCardThanTheFocusedOne_KeepsItInTheLargePicture` failed one time on two processor cores: the menu was still there after Escape. The cause is not known.

## State on 2027-01-02

- A third test of the same form failed one time: `PanelStartPageTests.Show_WithAndWithoutCards_LogsNoBindingError`, in a full run of the Studio suite (6907 tests) on `66bc2d33d`, at the end of the plan of the Engine folder. The run was quiet, so the message was not kept. The test then passed three times, alone with the tests of `Views.Shell.Projects`.
- The test replaces `Logger.Sink` as the pin test does. A second run of the suite, on a clean copy of the same commit, had no failed test.
