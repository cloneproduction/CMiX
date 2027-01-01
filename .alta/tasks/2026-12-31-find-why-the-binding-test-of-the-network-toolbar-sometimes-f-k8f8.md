---
title: "Find why the binding test of the network toolbar sometimes fails"
kind: problem
status: pending
created: 2026-12-31
summary: "ToolbarNetworkTests.Bindings_InEachCase_LogNoError failed two times on 2026-12-31 and passed in all the other runs. The cause is not known, and its message does not show which binding failed."
---

## Why

- The test failed once in a Shell run during step 3.3 of the class size plan, and once in a Shell run on commit `8f65ae21e`. It found three lines "An error occurred binding".
- It then passed in 3 Shell runs on `7f37a539d` (before the phase), in 3 on `8f65ae21e`, and in the full Studio suite on `580315a55`. So it is not known if the phase causes it.
- The message of the test cuts the text of the binding errors, so the failed binding has no name.
- Not proven: the test replaces the global `Logger.Sink`, so it can also record an error of another test that runs at the same time.

## What to do

1. Make the assertion print only the binding errors, with their full text.
2. At the next failure, read which view the binding belongs to. Correct that view, or make the test record only the errors of its own window.

## Where

`CMiX.Studio.Avalonia.Tests/Views/Shell/Networking/ToolbarNetworkTests.cs`, `CMiX.Studio.Avalonia.Tests/Support/RecordingLogSink.cs`
