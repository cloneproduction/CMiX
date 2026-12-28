---
title: "Correct the failing test of the public fields of SyncPeer"
kind: problem
status: pending
created: 2026-12-28
summary: "SyncPeerSurfaceTests.Fields_OfThePeer_AreNotPublic fails because SyncPeer has the public constant OlderStoreText."
---

## Why
The Core suite fails on `Fields_OfThePeer_AreNotPublic`: "Collection: [System.String OlderStoreText]". The constant is in `CMiX.Foundation/Networking/SyncPeer.cs:21`. The Studio uses it in `PeerErrorToTextConverter` and its tests.

## What to do
Decide: let the Studio read the constant from another type, or allow this constant in the test with its reason.

## Where
- `CMiX.Foundation/Networking/SyncPeer.cs`
- `CMiX.Core.Tests/Networking/SyncPeerSurfaceTests.cs`
- `CMiX.Studio.Avalonia/Views/Shell/Networking/PeerErrorToTextConverter.cs`
