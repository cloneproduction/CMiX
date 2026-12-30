---
title: "Name the sender in the messages of the engine"
kind: problem
status: pending
created: 2026-12-30
summary: "Two primary engines on one prefix send on the same channels, and the line and the numbers jump between them."
---

## Why
A message of `EngineMessagePublisher` and an output of a modulator do not name their sender (`docs/sync.md`, The outputs of the modulators).

## What to do
Decide first if two primary engines can happen in a show. Then put the sender in the message, or refuse the second primary engine. Studio and engine must update together.

## Where
`CMiX.Engine/csharp/CMiX_ENGINEUtils/EngineMessagePublisher.cs`, `CMiX.Foundation/Networking/EngineMessageReader.cs`
