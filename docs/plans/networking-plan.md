# Networking plan

Status: approved on 2026-12-11. It runs on the branch `refactor/sync-peer`, in the worktree `D:\scratch\CMiX\58237a74-sync`.
The owner checks the branch at the end, before the merge into `refactor/tree-structure`.
Baseline: commit `7d1809336`. 299 sync tests pass, 0 fail, 0 skip, with a real Memurai (2026-12-11).

## Purpose

The operator at Dataland edits in the Studio, and every engine shows the edit during the show. A developer must be
able to change one rule of this sync before a show without reading the 1,350 lines of `SyncPeer`. After this plan the
sync works exactly as before, in small classes with one job each.

## The promise: what does not change

A step that breaks one of these is wrong, also when all tests pass.

| What | Stays |
|---|---|
| Redis | The keys, the fields, the order of the writes, `SyncProtocol.Version` 4. |
| The wire | No type of `Networking/Messages` moves or changes its name. The type names travel. |
| The vvvv patch | `SyncPeer` (`IsJoined`, `SnapshotApplied`, `Status`, `IsInSync`, `AppliedMessages`, `ErrorMessage`), `MainloopQueue`, `EngineHost`, `SyncOptions`: same names, same namespace. New types are `internal`, so the node browser shows no new node. |
| The Studio | Every binding to the peer. `PropertyChanged` still has the `SyncPeer` as its sender: `SettingsSync` checks it. |
| The code that makes a peer | `SyncPeer(ISyncTarget, ControlMessenger, Func<SyncOptions, ISyncStore>)` and the registrations of `AddCMiXCore`. |
| The times | All the values of `SyncTimings.Default`. |

## The rules of behaviour that stay

The executor of a step reads this list first. The numbers are used in the steps.

**Start and stop**

- B1. `Start` and `Stop` return at once. `Start` stops the old run first.
- B2. The order of `Stop`: dispose the compactor, end the run, cancel the follower, cancel the run, leave the store event.
  Then, in the background: wait for the loops and the last compaction (at most `StopTimeout`), dispose the store,
  complete `Stopped`.
- B3. The reset of the state goes through the dispatcher after the queued writes of the loops.
- B4. A run that has ended changes nothing. The check runs inside the dispatched action when it executes, not when it is posted.
- B5. These dispatched actions have no such check today, and get none: the reset of `Stop`, the activity, the connection
  event, the notification of `PendingMessages` after a send, the error "This peer does not write.", the three captures (push, start
  check, compaction). The compaction needs this: its last run ends after `Stop` (B2).
- B5b. With no dispatcher, an action runs at once on the thread of the caller, and its error is thrown to that caller at once.
- B6. These live as long as the peer, not as long as a run: the outgoing queue, the memory of the applied messages, the
  join lock. A new run waits for the join of the old run.

**Apply**

- B7. A snapshot: apply to the target, forget the applied IDs, raise `SnapshotApplied`, then move the position.
- B8. A message: apply to the target, count it, move the position, then raise `MessageApplied`. A failed apply shows the
  error, and the position still moves.
- B9. One read batch is one dispatched action. Own messages, other protocols, duplicates and corrupt entries only move the position.

**Join and push**

- B10. Push: discard the queue, wait for the append in flight, capture, append, write the snapshot, trim, then set the four
  state values in one action.
- B11. Pull: stop the follower, discard the queue, wait for the append in flight, read the snapshot, check its protocol, and
  only then read the tail. A check that fails reads no tail.
- B12. The start check captures the project only when the protocol is equal and the tail is not past the snapshot. The capture
  costs time on the UI thread.
- B13. The end of a join: clear the error, set `IsJoined`, start the follower. `IsJoined` opens the messenger and the queue
  before it raises `PropertyChanged`.
- B14. The end of the lock: clear the activity, then release. A cancel ends in silence. Any other error goes to `ErrorMessage`.
- B14b. Nothing in the store (no snapshot, no tail): a writer pushes, a reader joins at zero. A writer that needs an update does neither.
- B14c. The re-join after a gap stops the follower first. When the snapshot is not ahead any more it only replays, and it keeps the queue.
- B14d. "Update needed" stays until `Stop`. A newer store lets no push through. An older store lets a push through and no pull.
- B14e. The engine joins by itself with a growing backoff. It makes no try while the store is older: the 2 s check joins after the push.
- B14f. The error of an older store and of the connection is cleared only when `ErrorMessage` still shows that text.

**Follow, check, reconnect**

- B15. A new start of the follower has a new token, a new wake signal and a new time of the last read.
- B16. The recovery flag covers the whole recovery. The 2 s check skips its gap test while the flag is set.
- B17. The 2 s check takes the own position before it reads the tail. It reads the oldest entry only when the snapshot is ahead.
- B18. A reconnect retries a failed compaction, wakes the follower and, when not joined, joins (engine) or checks (Studio).

**Compaction**

- B19. A capture waits until `PendingMessages` is 0 and `LastAppliedId` is at or above `LastSentId`.
- B20. `LastSentId` changes before the entry leaves the queue. The changes of `LastAppliedId` and `PendingMessages` release
  a capture that waits.
- B21. `SendMessage` fills the queue also while the peer is not joined. The queue appends only while it is open. An entry that an ended
  run appended stays in the queue for the next run.
- B22. Every store wait uses `ConfigureAwait(false)`. Push and Pull start on the UI thread.
- B23. The status, `IsStarted` and the flags change at once in `Start` and `Stop`, before their dispatched notification.
- B24. `SetDispatcher`, `IsWriter`, `ListPeersEnabled` and `CompactionEnabled` can change at any time. They are read when they are used.

## What the tests miss today

I ran the 299 tests with coverage. The tests are good, but they leave these holes. A refactor could break them in silence.

| Hole | Why it matters |
|---|---|
| **Nearly all tests run with no dispatcher.** The Studio and the vvvv engine always run with one. | The order of the dispatched actions (B3, B4, B7) is different there. This is the largest hole. |
| `Follower_AfterALongPause_ChecksTheGap` passes, but the stale pause code never runs. The 2 s check repairs the gap first. | A suspended engine has no real test. |
| A control that throws during an apply (B8). | The engine must go on with the next message. |
| A snapshot that throws on the dispatcher thread. | The error must reach `ErrorMessage` and not stop the peer. |
| A store that connects late with no event, and an unexpected error of the run. | The poll and the error text. |
| More than 1,000 applied messages. | The memory must drop the oldest ID. |
| The order of the store writes, of the status changes and of the events. | No test records it. Only end states are checked. |

## The target

```
SyncPeer                  public members, commands, Start, Stop, the loops
├─ ConnectionWatcher      connect, lost, back                                uses PushPull, StreamFollower, SnapshotCompactor
├─ StoreCheck             every 2 s: writes the own peer key, finds a gap    uses PushPull, StreamFollower, SnapshotCompactor
├─ PushPull               push, pull, start check, the join lock             uses StreamFollower, MessageApplier, SnapshotWriter
├─ StreamFollower         reads new messages, repairs a gap                  uses MessageApplier
├─ SnapshotCompactor      when to write a snapshot                           uses SnapshotWriter
├─ SnapshotWriter         writes a snapshot and trims, one copy
└─ MessageApplier         decode, apply, replay

Below all of them:
   SyncRun                one Start to one Stop: the store, the token, the times, the check of B4
   SyncState              status, positions, counters, error text
   SyncDispatcher         runs an action on the thread of the host
   SyncRules              decisions, pure functions
```

No part knows `SyncPeer`, and no part uses a part above it. `SyncPeer` makes new parts at each `Start` and holds them in one private record
`Running`, in one field. So a caller never sees the parts of two runs together. `EngineHost` does the same.

`SnapshotCompactor`, `StreamFollower`, `StoreCheck` and `StoreCheckResult` become `internal`, because they take internal types. The vvvv
patches use none of them. The new files go into the folder that fits: `SyncState` in `Status`, `SnapshotWriter` in `Store`,
`StoreCheck` and `ConnectionWatcher` in `Workers`, the others in `Networking`.

## How each step is kept safe

1. One commit per step. A revert of the newest commit gives back the working state. No push before the last check of the owner.
2. **No assertion of an existing sync test changes.** A step may change a name or a constructor call in a test. If a test needs
   another change, the executor stops and asks.
3. A step moves code. It fixes nothing and improves nothing. A found bug goes into the report.
4. Each step runs the sync tests with the real Redis once (about 40 s):
   `--filter "FullyQualifiedName~Tests.Networking|FullyQualifiedName~Tests.Engine|FullyQualifiedName~EnginePatchNamesTests"`.
   A skipped Redis test is a failure.
5. The main agent reads the whole diff against B1 to B20 before the next step.
6. A test that fails once is not run again until it passes. The executor reads the code and finds the reason.
7. The owner checks vvvv once, at the end, on this branch. The lists after phases 2 and 3 are part of that check.

## Phase 0: close the holes first

Only tests. No file outside `CMiX.Core.Tests` changes. Every new test passes on the code of today.

| Step | What | Complexity | Done when |
|---|---|---|---|
| 0.1 | `SyncPeerSurfaceTests`: the list of the public members and their types, the constructor, and the `SyncPeer` as the sender of `PropertyChanged`. | 2 | The tests pass |
| 0.2 | `SyncPeerDispatcherTests`: eight scenarios with a dispatcher on its own thread: join, pull, push, start check, recovery after a trim, restart during a join, stop, compaction. | 3 | The tests pass |
| 0.3 | A test for each other hole of the table. The stale pause test gets a long heartbeat, so only the follower can find the gap. | 3 | The coverage reaches the lines |
| 0.4 | `SyncPeerTraceTests`: a recorder writes the store writes, the target calls, the status changes and the events in order, with a silent heartbeat. Six scenarios: Studio start on an empty store, engine join, pull, push with queued edits, restart, outage with a trim. The expected order is in the test. | 4 | The class passes three times |
| 0.5 | The mutation check, in a scratch copy: remove one guard, run the matching test class once, and see a failure. At most 12 guards, one after the other, no loop. A guard that no test misses gets a test. Nothing but the new tests is committed. | 3 | Every guard has a failing test |

The guards of 0.5: the checks of B4 in the apply, the sent position, the 2 s check and the recovery; the ended check in a join and
in a push; the own message and the duplicate in B9; the recovery flag; the position before the tail; the caught up test of B19; the
open and close of the queue; the wait for the append in flight.

Owner check: none.

## Phase 1: the names

| Step | What | Complexity | Done when |
|---|---|---|---|
| 1.1 | `HeartbeatAsync` becomes `WritePeerAsync`, `HeartbeatInterval` becomes `StoreCheckInterval`, `HeartbeatTtl` becomes `PeerTimeToLive`, `Presence` becomes `StoreCheck`, `PresenceTick` becomes `StoreCheckResult`. The tests that carry an old name get the new one. | 1 | `git grep -nwiE "heartbeat\|presencetick"` finds nothing in the code |

```csharp
// Before
await _store.HeartbeatAsync(_peerId, _fields(), _timings.HeartbeatTtl);
// After
await _store.WritePeerAsync(_peerId, _fields(), _timings.PeerTimeToLive);
```

## Phase 2: the base

| Step | What | Protects | Complexity | Done when |
|---|---|---|---|---|
| 2.1 | `SyncRules`: the protocol of a snapshot, the gap, the replaced store, the status from the flags. The callers keep their own store reads, in their order. | B11, B12, B17 | 2 | `SyncRulesTests`, with no store |
| 2.2 | `SyncDispatcher` takes the four dispatch methods (B5b). `SyncState` takes the state, the flags, the older store text and the error rules. `SyncPeer` forwards each member and raises `PropertyChanged` as itself. Setters stay on `IsJoined` and `ErrorMessage`: a test and `ProjectSession` use them. | B13, B20 | 4 | 0.1, 0.4, `BadgeSyncStatusTests`, `SettingsSyncTests` |
| 2.3 | `SyncRun.DispatchAsync` dispatches with its own check. `IsCurrent` goes. `Stop` ends the run before it clears the field. The actions of B5 use `SyncDispatcher`. | B2 to B5 | 4 | 0.2, `SyncPeerRestartTests`, `SyncPeerStopTests` |

```csharp
// 2.1 Before, in four places
if (snapshot != null && SyncProtocol.IsNewer(snapshot.Protocol)) { await MarkUpdateNeededAsync(run); return; }
if (snapshot != null && SyncProtocol.IsOlder(snapshot.Protocol)) { await MarkStoreOlderAsync(run); return; }
// 2.1 After. It takes only the protocol, so no read moves (B11).
switch (SyncRules.DataOf(snapshot?.Protocol))
{
    case StoreData.Newer: await MarkUpdateNeededAsync(run); return;
    case StoreData.Older: await MarkStoreOlderAsync(run); return;
}

// 2.2 Before
[ObservableProperty] private bool _isJoined;
// 2.2 After
public bool IsJoined { get => _state.IsJoined; set => _state.IsJoined = value; }

// 2.3 Before
await DispatchCurrentAsync(run, () => LastSentId = id);
// 2.3 After
await run.DispatchAsync(() => _state.LastSentId = id);
```

Owner check at the end, with vvvv:
1. Start the Studio and the patch. The badge says Connected, and the patch shows the scene.
2. Drag a slider. The engine follows, and the applied count grows.
3. Open the Network panel. The peers show with lag 0.

## Phase 3: the parts

Bottom up. After each step `SyncPeer` is smaller and everything runs.

| Step | What | Protects | Complexity | Done when |
|---|---|---|---|---|
| 3.1 | `MessageApplier`: decode, batch, replay, snapshot apply. `AppliedMemory` stays with the peer. `SyncPeer` raises the two events as itself. The making of an envelope goes to `MessageEnvelope.Of`, for the send and the push. | B7 to B9 | 3 | `SyncPeerFollowerTests`, trace |
| 3.2 | `SnapshotWriter` for the push and the compactor. `SnapshotCompactor` takes the run and `SyncState` and no `SyncPeer`. | B10, B19, B20 | 3 | `SnapshotCompactorTests` |
| 3.3 | `StreamFollower` gets its start, its stop and the gap repair. Each start makes a new token, wake and time. | B15, B16 | 4 | `SyncPeerRecoveryTests`, the stale pause test |
| 3.4 | `PushPull`: push, pull, re-join, the start check, the engine join with its backoff. The join lock comes from the peer. | B6, B10 to B14 | 5 | Join, send, start check and restart tests, trace |
| 3.5 | `StoreCheck` takes the reaction to what it finds. It still waits for the re-join that it starts. | B16, B17 | 4 | Recovery and restart tests |
| 3.6 | `ConnectionWatcher`: the first connect and the connection event. `SyncPeer` becomes one file. The eleven partial files are gone. | B18 | 4 | `SyncPeerStopTests`, the Redis outage tests |

```csharp
// 3.1 Before, in SyncPeer
private async Task ReplayAsync(SyncRun run, StreamPosition position)
// 3.1 After, in MessageApplier
public async Task ReplayAsync(StreamPosition position)

// 3.2 Before
new SnapshotCompactor(this, _target, run.Store, action => DispatchAsync(action), run.Timings);
// 3.2 After
new SnapshotCompactor(run, _state, snapshotWriter);   // SyncPeer tells it each message: OnMessage(message)

// 3.3 Before, in SyncPeer
new StreamFollower(run.Store, () => LastAppliedId, entries => ApplyEntriesAsync(run, entries), () => OnFollowerErrorAsync(run, cts), run.Timings);
// 3.3 After
_follower.Start();

// 3.4 Before, in SyncPeer
public Task PushAsync() => PushAsync(Volatile.Read(ref _run));
// 3.4 After, in SyncPeer. The check of the writer stays before the check of the run.
public Task PushAsync()
{
    if (!IsWriter) return ShowNotAWriterAsync();

    return _running?.PushPull.PushAsync() ?? Task.CompletedTask;
}

// 3.5 Before: two classes and a callback
new Presence(store, _peerId, HeartbeatFields, () => ListPeersEnabled, () => LastAppliedId, tick => OnPresenceTickAsync(run, tick), timings);
// 3.5 After
new StoreCheck(run, _state, _pushPull, _follower, compactor);

// 3.6 Before
public partial class SyncPeer   // eleven files
// 3.6 After
public class SyncPeer    // one file
```

Owner check at the end, with vvvv: the list of phase 2, then
4. Pull the network cable or stop the Redis service for 20 s. The badge says Reconnecting. Edit a slider.
5. Start Redis again. The badge says Connected, and the engine gets the edit.
6. Press Connect in Preferences twice, fast. The badge comes back.

## Phase 4: the rest

| Step | What | Complexity | Done when |
|---|---|---|---|
| 4.1 | The reading and writing of the hash fields leaves `RedisSyncStore`: the snapshot and the peer each get one static class. The names and the order of the fields stay. | 2 | `SyncStoreContractTests`, `RedisSyncStoreIntegrationTests` |
| 4.2 | `ARCHITECTURE.md` and `docs/DEVELOPMENT.md` get the new classes and names. | 1 | `git grep` finds no old name |
| 4.3 | The three suites, once. Then the old and new check: the Console of the baseline commit follows the new Studio, and the new Console follows a Studio of the baseline commit. Both use their own key prefix. | 5 | Both Consoles join and apply edits |

```csharp
// 4.1 Before, in RedisSyncStore: a loop with a switch on the five fields
// 4.1 After
return SnapshotFields.Read(entries);
```

Owner check, the last one, with vvvv and the show project:
1. Start the Studio first, then the engine. Then the engine first, then the Studio.
2. Change a value, add a layer, remove it, undo, select, load a preset.
3. Open another project. The engine shows it.
4. Change the project while the Studio is off line, then Push. Do it again, then Pull.
5. Restart Redis. Restart vvvv. Each comes back by itself.
6. Run the show project for 30 minutes. The lag stays 0 and `ErrorMessage` stays empty.

After this check the owner says merge. Then this file goes.

## Found bugs, not in this plan

They stay as they are, so a difference after a step is always a mistake of the step.

1. An engine on the data of a newer CMiX reads the full snapshot about every 10 s, without an end.
2. The 2 s check waits for the re-join that it starts. A re-join of more than 6 s takes the peer off the peer list.
3. A connection event that was posted before `Stop` can still change the state after it (B5).
