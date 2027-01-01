---
title: "Wait for the GPU in the test sender of the Spout copy"
kind: problem
status: pending
created: 2027-01-01
summary: "A test of the Spout copy failed one time with a black pixel. The test sender shares its texture and does not wait until the GPU has filled it."
---

## Why

`SpoutTextureCopyTests.Copy_AChannel_WritesItsBytesAsGray(Red, 29)` failed one time on 2027-01-01: expected 4279505940 (0xFF141414), actual 4278190080 (0xFF000000, black). Its class then passed 7 of 7 runs.

`SpoutTestSender.MakeTexture` makes a shared texture with no keyed mutex, then calls `context.Flush()`. Flush sends the work to the GPU and does not wait for its end. Another device can then read the texture before it is filled. A red of 0 with an alpha of 255 fits this: the channel pass ran on an empty source.

This is the probable cause, read in the code. It is not proved by a measure. In the Studio the next frame corrects such an image, so the fault is only in the test.

## What to do

- In `MakeTexture`, wait until the GPU has ended its work: an event query, then `GetData` until it answers, with a time limit that fails with a clear text.
- Run the class many times on a busy machine, before and after, to prove the cause.

## Where

- `CMiX.Studio.Avalonia.Tests/Support/SpoutTestSender.cs`, `MakeTexture`
