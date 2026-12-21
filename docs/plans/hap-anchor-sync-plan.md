# Plan: the HAP player plays from the anchor of the primary

## Purpose

At Dataland, several engine peers show one HAP clip on several walls of the room. When the operator presses Play,
Seek or Direction in the Studio during a show, all walls must show the same frame and play the same sound, at once and
for the whole clip. The image sequence does this today through the `Playhead` channel, and it works on site. The HAP
player must do the same, with the same pattern as the modulators.

## The problem today

The operator presses Play. The value reaches each engine peer through Redis, in a different frame on each peer.

- `Playhead.AnchorTime` anchors the change at the time of the update that sees it, because `ChangeTime` is null
  (`CMiX.Hap/CMiX.Hap/Playback/Playhead.cs:108-113`). `HapPlayerNode` gives null when the `changeTime` pin is NaN,
  its default (`HapPlayerNode.ChangeTimeOf`).
- So a peer that sees Play later anchors later. All peers count from the same clock (`Clock.Total Seconds`), so the
  gap does not grow. It never closes either, until the next change.
- Proof: `PlayheadSyncTests.Update_PlaySeenInOtherUpdatesWithNoChangeTime_AnchorsAtTheUpdate`
  (`CMiX.Hap.Tests/Playback/PlayheadSyncTests.cs:56`) shows frame 37 on one peer and frame 40 on the other.

## The pattern to copy: the modulators

- `TimestampedChannelSync` (`CMiX.Engine/csharp/CMiX_ENGINEUtils/TimestampedChannelSync.cs`): the primary sends
  `(TimeStamp, Value)` each frame (lines 156-162), in the shape `(double, T?)` (lines 104-105). A secondary keeps
  64 samples and applies the newest sample with `TimeStamp <= now - delay` (lines 167-212). With no sample, it writes
  nothing and the channel keeps its value (lines 167-168).
- A modulator computes its value on every peer into a local channel, kept in the slot `Computed`. Its operation
  `Connect` holds `Consume` (Channel A = the public channel, Channel B = `Computed`). At the root,
  `IModulatorOutput.Connect` runs in an `If` whose condition is Unbound OR `IsPrimary`. So the primary writes the
  public channel, and on a secondary only `BindChannel` writes it.
- The parameters read the public channel on every peer. The primary reads its own value back. This is harmless,
  because the part that computes and the part that reads are not the same.

## The design

Rule of the owner: the HAP player is a player that can be controlled. No name in CMiX.Hap refers to sync, sharing
or the primary. Only the VL root knows why a pin is connected.

`HapPlayerNode` gets one output and one input, and keeps the two parts apart, as a modulator and its parameter:

- `anchor` (out) is always computed from the transport pins, on every peer, as today. This is the part that computes.
- `playFrom` (in): when connected, the node shows the frames and plays the sound from `playFrom`. When not connected,
  it shows its own `anchor`, as today. This is the part that reads.

The VL is then the modulator pattern, with no new idea:

- Every peer: `HapPlayer.anchor` goes into a local channel with `EnsureValue`. The value of the public anchor channel
  goes into `HapPlayer.playFrom`.
- The primary: `Connect` copies the local channel into the public channel with `Consume`.
- A secondary: `BindChannel` writes the public channel.

On the primary, `playFrom` gets its own anchor back. This is harmless: the pins still drive `anchor`, so Play and Seek
work. The primary shows its change at most one frame later.

What an anchor is: "frame F at clock time T, direction D, speed S". Each peer computes the frame from the anchor and
the shared clock: `ClockExtrapolation.TicksAt` is a pure function of the anchor and the time. So two peers that play
from one anchor show one frame.

Why an anchor and not a frame, as the sequence:

- The read-ahead predicts the next frames from the anchor (`Playhead.FramesAhead`, `Playhead.cs:51-68`). A frame that
  comes each update gives nothing to predict.
- The audio follows the exact clock position of the anchor (`Playhead.MediaSecondsAt`, `Playhead.cs:72-76`). A frame
  number each update gives steps in the sound.

What a secondary gets:

- Picture: at a change, the secondary gets the new anchor some frames late, then jumps onto the line of the primary.
  One short skip, no lasting gap. At Pause, the secondary steps back by those frames, then holds. `ShownFrame` allows
  this step back, because the shown frame is not in the candidates.
- Sound: Play, Pause, Direction and PlayMode snap or fade. A gap under 100 ms is no jump
  (`CMiX.Hap/Audio/DriftCorrection.cs:15`): after a Speed change the sound slews at 0.5 percent
  (`DriftCorrection.cs:12`) and reaches the primary in about 4 to 8 seconds, with no click.
- Between changes, the anchor does not change. All peers show the same frame at the same clock time, at their own
  frame rate. A Redis outage keeps the last anchor, so the walls stay in sync until the next change.
- Change of primary: the new primary sends its own `anchor`, which it computed from the changes it saw late. The walls
  make one small jump, of the frames of that delay, at the change of primary only.
- Generation: frames are keyed by index. `FrameWindow.Keep` (`FrameWindow.cs:118`), `ReaderRequest.Holds` and
  `AudioRenderer.Correction` (`AudioRenderer.cs:152`) compare the generation with `!=`, so a received anchor with
  another generation is a change and nothing more. A generation that goes down only switches off
  `TryLeaseNewestBefore` (`FrameWindow.cs:91`). Step 1.3 proves it with a test.

The record holds more than the anchor:

- A clip key, so a player never plays from an anchor of another clip (D2).
- `PlayMode` and `Speed` of the transport that made the anchor. The player folds the position with that play mode,
  not with its own pins, which can come some frames later. `Speed` gives the audio velocity and the read-ahead step;
  while paused it sets the count of candidates in `ShownFrame`, as today. `Playing` is not needed: `AudioDirection` is
  already 0 when the anchor speed is 0.
- `Direction` comes from `Anchor.Direction`. The time base is `Clock.Total Seconds` on every peer
  (`CMiX_ENGINE.Definitions.vl:4908` and `61912`). The audio offset stays per peer.

```csharp
public sealed record PlaybackAnchor(string ClipKey, PlayheadAnchor Anchor, PlayMode PlayMode, double Speed);
```

## Decisions

- D1. Decided: the record is `PlaybackAnchor`, the pins are `anchor` (out) and `playFrom` (in), and the methods are
  `Playhead.PlayFrom` and `ClipPlayer.PlayFrom`.
- D2. Decided: the clip key stays, so a player never shows wrong frames at a switch of clip. The player computes it
  from the clip it opened: the file name plus `TotalTicks`. The path is not the same string on every peer (the engine
  maps each path onto local roots, `CMiX.Engine/csharp/CMiX_ENGINEUtils/ResolvePath.cs:8`), so the key does not use
  the folder. VL does nothing for it. A test with two roots proves it.
- D3. Decided: Delay In Frames 0 for the anchor channel. The anchor holds its own clock time, so it needs no delay.
  A secondary gets a change about 1 frame after the primary, in place of about 3 frames with 2.5.
- The master renders nothing, but it runs the `HapPlayer` and opens the clip, as it reads the folder of a sequence
  today. Without an open clip it has no anchor to send.
- Removed: a `SetPrimary` operation. The two parts of the node make it needless.
- Open, for the talk at the end: the same clip opened again. The clip key is the same, so a secondary that opens
  faster than the master plays on the old anchor until the new one comes, then jumps. It happens only on a new Open of
  the same file. A fix needs an open count from the master in the key.

## Names

| Name | Keep, change, add | Reason |
|---|---|---|
| `PlayheadAnchor` | Change: internal to public | `PlaybackAnchor` holds it, and MessagePack needs a public type. |
| `PlaybackAnchor` | Add | The anchor and the transport that made it. The value of the anchor channel. |
| `PlaybackAnchor.ClipKey` (D2) | Add | A player never plays from an anchor of another clip. |
| `PlaybackAnchor.PlayMode`, `.Speed` | Add | The transport that made the anchor, for the fold, the audio and the read-ahead. |
| `ClipSession.ShownPlayhead` | Add | The second playhead, the one that shows. As `ShownFrame`. |
| `ClipSession.ClipKey` | Add | The key of the open clip: the file name plus `TotalTicks`. |
| `ClipPlayer.Show` (private) | Add | The shared body of `Update` and `PlayFrom`: the steps after the playheads move. |
| `ShownFrame.Choose(..., PlayMode, double speed, ...)` | Change | Takes the play mode and the speed, not a `Transport`, so no transport is made each frame. |
| `Playhead.Update` | Keep | The playhead of the pins. |
| `Playhead.PlayFrom` | Add | Sets the anchor and gives the position. A second named method, no flag. |
| `ClipPlayer.Update` | Keep | As today, when `playFrom` is not connected. |
| `ClipPlayer.PlayFrom` | Add | Moves the playhead of the pins, then shows and plays from the given anchor. |
| `ClipPlayer.Anchor` | Add | The `PlaybackAnchor` of the playhead of the pins, null when no clip is open. |
| `HapPlayerNode` pin `anchor` | Add (out) | Always from the transport pins. |
| `HapPlayerNode` pin `playFrom` | Add | Null: the node shows its own `anchor`. |
| `HapPlayerNode` pin `changeTime` | Keep | Unused after this plan. Its removal is a question at the end. |
| `TransportPins` | Add | `TransportOf` and `ChangeTimeOf` leave `HapPlayerNode`, which has 248 lines of the 250 allowed. |
| `PlayheadPlayFromTests`, `ClipPlayerPlayFromTests` | Add | The tests of `PlayFrom`, next to the Playhead and ClipPlayer tests. |
| VL `VideoPlayer.AnchorChannel` | Add | The public anchor channel, as `OutputChannel` for the playhead. |
| VL `VideoPlayer.Connect` | Add | Holds both `Consume` nodes: the playhead and the anchor. As the modulators. |
| VL slots of the two local channels | Add | `Connect` reads them, as `Computed` in the modulators. |

A pin name is a VL name: change it only before the owner patches.

## Phase 0: probes

### Step 0.1: the record goes through MessagePack and into VL (complexity 2, Opus)

- Make `PlayheadAnchor` public and add `PlaybackAnchor` in `CMiX.Hap/CMiX.Hap/Playback/`, in one commit. vvvv must be
  closed (CMiX.Hap/CLAUDE.md).
- Add `ImportType` for both types in `CMiX.Hap.Nodes/AssemblyInfo.cs` (lines 11-17 import each type by hand). Without
  it, the owner cannot make the channel of step 2.2.
- Add both names to `CMiX.Hap.Tests/PublicTypesTests.cs` (lines 11-27).
- A probe test in `CMiX.Core.Tests/Networking/` (CMiX.Core references CMiX.Hap): serialize `(double, PlaybackAnchor?)`
  with `MessagePackSerialization`, read it back, compare. Also a null value. Records with no attribute already go
  through this serializer (`CMiX.Foundation/Networking/Messages/MessageSelectItem.cs:6`), and VL.IO.Redis uses it.
- Limit: CMiX.Core.Tests runs VL.Serialization.MessagePack 0296, the engine runs 0497. The proof in vvvv is step 2.2.
- Done when: the probe passes and `PublicTypesTests` passes. If the probe fails, stop and report.

### Step 0.2: Consume after Connect stops (owner step, in vvvv)

- Question: when the root stops calling `Connect` (a primary becomes a secondary), does `Consume` stop copying the
  local channel into the public channel? Does the public channel keep a stale value?
- The owner checks it with a modulator: two engine peers, change the role of the primary, look if the old primary
  still writes. The answer decides if `Connect` needs a `Disconnect`. It holds for the modulators, the sequence and
  the anchor alike.

## Phase 1: C# in CMiX.Hap (vvvv closed during the whole phase)

### Step 1.1: TransportPins leaves HapPlayerNode (complexity 1, Sonnet)

- Move `TransportOf`, `ChangeTimeOf` and the fields `transport` and `transportSpeed` into a new internal class
  `TransportPins` in `CMiX.Hap.Nodes/Texturing/Sources/`. No change of behaviour.
- Add `SourceTree.Files("CMiX.Hap.Nodes")` to `FileSizeTests` (`CMiX.Hap.Tests/FileSizeTests.cs:16` scans only
  CMiX.Hap today).
- Done when: CMiX.Hap.Nodes builds, `FileSizeTests` and `OneTypePerFileTests` pass. No HapPlayerNode test exists.

### Step 1.2: Playhead.PlayFrom (complexity 2, Opus)

```csharp
// after, next to Update
public PlayheadPosition PlayFrom(PlayheadAnchor given, PlayMode mode, double time)
{
    anchor = given;
    EndAtTheEnd(mode, time);
    return PositionAt(mode, time);
}
```

- One comment line on `PlayFrom` says the rule below: nothing in the compiler keeps it.
- A `Playhead` gets `Update` or `PlayFrom`, never both: the playhead of the pins gets `Update` only, the shown
  playhead gets `PlayFrom` only (step 1.3). So the `last` transport of a playhead always comes from one source, and a
  change of primary replays no old change.
- `EndAtTheEnd` runs in `PlayFrom`: it is the same rule on the same clock. Without it a secondary shows the last frame
  in PlayOnceAndEject, and its `ended` pin is false, some frames too long.
- Tests in `CMiX.Hap.Tests/Playback/PlayheadPlayFromTests.cs`:
  - `PlayFrom_AnchorOfAnotherPlayhead_GivesItsFrame`: one playhead gets Play late; with `PlayFrom` of the anchor of
    the other, both show the same frame at each time.
  - `PlayFrom_EndedAnchorInPlayOnceAndEject_GivesNoFrame`.
  - `PlayFrom_PingPongAnchor_GivesTheFrameOfTheReturnLeg`.
- Done when: the new tests and the five Playhead test classes pass (Direction, FramesAhead, PlayMode, Sync,
  Transport).

### Step 1.3: ClipPlayer.PlayFrom and ClipPlayer.Anchor (complexity 4, Opus)

- The session holds two playheads of one time table: the playhead of the pins (today's `Playhead`) and the shown
  playhead. Read `ClipOpening` and `ClipSession` to add the second one. All code that reads `session.Playhead` for
  the frames, the read-ahead and the audio (`ClipPlayer`, `ShownFrame`) reads the shown playhead.
- `Update(Transport transport, double time, double fps)`: as today, the playhead of the pins gets `Update`. The shown
  playhead gets `PlayFrom` with the anchor of the pins. So the shown playhead is always the one that the rest reads.
- `PlayFrom(PlaybackAnchor given, Transport transport, double time, double fps)`:
  - The playhead of the pins gets `Update(transport, time)`, so `Anchor` keeps following the pins.
  - When the clip key of `given` is the key of the open clip: the shown playhead gets `PlayFrom(given.Anchor,
    given.PlayMode, time)`, and the frame choice, the read-ahead and the audio use `given.PlayMode` and `given.Speed`.
  - Else (another clip, or no clip yet): the shown playhead plays from the anchor of the pins, as in `Update`.
- `ShownFrame.Choose`, `RequestFrames` and `PublishAudio` take `PlayMode` and `Speed`, not a `Transport`. They read
  only these two. So no `Transport` is made each frame. `ShownFrameTests` changes with it.
- Share the body of `Update` and `PlayFrom` in one private method `Show`. `ClipPlayer` has 218 lines: keep it under
  250.

```csharp
// before, in Update
position = session.Playhead.Update(transport, time);
audioPosition = AudioPositionOf(session, transport.PlayMode, time);
shown.Choose(session, position, transport, engineFramesPerSecond);
RequestFrames(session, transport, time, engineFramesPerSecond);
PublishAudio(session, transport);

// after
public void Update(Transport transport, double time, double fps)
{
    if (!TakeSession())  // the opening and error checks of today, in a private method
        return;
    session.Playhead.Update(transport, time);
    Show(session.Playhead.Anchor, transport.PlayMode, transport.Speed, time, fps);
}

public void PlayFrom(PlaybackAnchor given, Transport transport, double time, double fps)
{
    if (!TakeSession())
        return;
    session.Playhead.Update(transport, time);
    if (given.ClipKey == session.ClipKey)
        Show(given.Anchor, given.PlayMode, given.Speed, time, fps);
    else
        Show(session.Playhead.Anchor, transport.PlayMode, transport.Speed, time, fps);
}

private void Show(PlayheadAnchor from, PlayMode mode, double speed, double time, double fps)
{
    position = session.ShownPlayhead.PlayFrom(from, mode, time);
    audioPosition = AudioPositionOf(session, mode, time);
    shown.Choose(session, position, mode, speed, fps);
    RequestFrames(session, mode, time, fps);
    PublishAudio(session, mode, speed);
}
```
- `Anchor`: the `PlaybackAnchor` of the playhead of the pins, null when no clip is open. Make a new record only when
  a part changes, so a frame with no change allocates nothing (as `TransportOf`).
- The clip key (D2) comes from the open session: the file name of the path and `TotalTicks`.
- Tests in `CMiX.Hap.Tests/Playback/ClipPlayerPlayFromTests.cs`, with the fixture clips of `ClipPlayerPlayTests`:
  - `PlayFrom_AnchorOfAnotherPlayer_ShowsItsFrame`;
  - `PlayFrom_Connected_AnchorStillFollowsThePins`;
  - `PlayFrom_OwnAnchorOfTheLastFrame_StartsAtPlay` (the master reads itself back);
  - `PlayFrom_AnchorOfAnotherClip_ShowsTheOwnAnchor`;
  - `ClipKey_OneClipUnderTwoRoots_IsTheSame`;
  - `PlayFrom_AnchorOfAnotherPlayer_GivesItsAudioPosition` (`ClipPlayerAudioTests` pattern);
  - `PlayFrom_LowerGeneration_ShowsTheRightFrame`;
  - `PlayFrom_SameGenerationOtherPosition_ShowsTheRightFrame` (back from a given anchor to the own anchor);
  - `PlayFrom_AnchorOfAnEarlierOpenOfTheSameClip_PlaysFromIt` (documents the open point of the same clip);
  - `Anchor_NoClip_IsNull` and `Anchor_NoChange_KeepsTheReference`.
- Done when: the new tests and all `ClipPlayer*Tests` and `ShownFrameTests` pass.

### Step 1.4: the pins of HapPlayerNode (complexity 2, Opus)

```csharp
// after, in Update
out PlaybackAnchor? anchor,
...
PlaybackAnchor? playFrom = null,
```

- `playFrom` null: `player.Update(...)` as today. Else `player.PlayFrom(playFrom, transport, time, fps)`.
- `anchor` is `player.Anchor`.
- The XML doc of each pin says what it is for, in STE, with no word about sync.
- Done when: CMiX.Hap.Nodes builds, `FileSizeTests` passes, and a `dotnet publish` of an export probe project proves
  the node.

### Step 1.5: README of CMiX.Hap (complexity 1, Sonnet)

- One short paragraph "Play from an anchor": `anchor` tells where the player plays, `playFrom` makes it play from
  another anchor. No word about sync: the README of the player says what the player does.
- Done when: the paragraph is in `CMiX.Hap/README.md`, with no em or en dash.

## Phase 2: VL (owner steps; the agent names nodes and pins only)

### Step 2.1: the sequence, as the modulators (owner step)

This removes the two writers of the `Playhead` channel today. It changes the sequence sync that works on site: the
owner checks it alone before step 2.2 starts.
- In `VideoPlayer.Update`, the local `Channel` (Integer32) goes into a slot.
- Move the `Consume` that `Update` holds today (`CMiX_ENGINE.Definitions.vl:4825`) into a new operation `Connect`:
  Channel A = the `Playhead` channel, Channel B = the slot.
- At the root, in the ForEach of `OfType VideoPlayer`: an `If` calls `VideoPlayer.Connect`, with the condition of the
  modulators: Unbound OR `IsPrimary`. So an engine with no Redis binding still plays its own sequence.
- Check in vvvv: two engine peers, a sequence plays, the secondary does not flicker. One engine with no Redis still
  plays a sequence.

### Step 2.2: the anchor channel (owner step)

- `VideoPlayer` gets a second public channel of `PlaybackAnchor`, with its own name in the channel path (for example
  "Anchor" next to "Playhead"), and the operation `AnchorChannel`. The Redis key is the prefix plus the channel path.
- In `Update`: `HapPlayer.anchor` goes into a second local channel with `EnsureValue`, kept in a slot. The value of the
  public anchor channel goes into `HapPlayer.playFrom`, on every peer.
- `Connect` gets a second `Consume`: Channel A = the anchor channel, Channel B = that slot.
- When no clip is open, `anchor` is null. `EnsureValue` writes null into the local channel, and null goes through to
  the secondaries (`TimestampedChannelSync.cs:177` applies it). A null `playFrom` shows the own anchor.
- At the root, a second `BindChannel (PubSub TimestampedChannelSync)` in the same ForEach: Channel = `AnchorChannel`,
  the same Primary, Redis Client and TimeStamp, Delay In Frames 0 (D3), Prefix = "{ActivationSpace}:anchors".
- Check in vvvv: the Latency pin of the second `BindChannel` is not NaN on the secondary. This proves the record
  with the MessagePack of the engine. On the primary, Play, Seek and Direction still work.

## Phase 3: live check by the owner (two engine peers and the Studio)

1. Play a HAP clip with sound: both walls show the same frame. Film both screens with one phone to compare.
2. Press Play, Pause, Seek, Backward, PingPong: the secondary skips once, then stays on the frame of the primary.
3. Change Speed: the picture follows at once, the sound follows in some seconds with no click.
4. Start the secondary after the primary plays: it joins the frame of the primary within a second.
5. Stop Redis for ten seconds during Loop: both walls stay in sync.
6. Switch the source from a sequence to a HAP clip and back: no wrong frame stays.
7. Change the primary during Loop and during PlayOnceAndHold at the end: one small jump at most, no restart.
8. With Delay In Frames 0, no secondary shows a jump between changes.
9. One engine with no Redis plays a sequence and a HAP clip alone.

## Phase 4: end

- The four suites once, and CMiX.Hap.Tests.
- docs/DEVELOPMENT.md: one paragraph on the playhead sync of the VideoPlayer, sequence and HAP (complexity 1, Sonnet).
- Ask the owner: remove the pin `changeTime`? Move the sequence to the anchor pattern later?
- Retrospective with one proposal for CLAUDE.md or memory. Then remove this plan when the owner confirms.

## Risks

- The primary shows its own changes one frame later, because it reads its anchor back through the channel. The order
  of `EnsureValue`, `Consume` and the read decides if it is zero or one frame. Phase 3 shows it.
- Change of primary: one small jump (see the design). Step 0.2 decides if the old primary stops writing.
- All engine peers update together. An old peer ignores the new channel or fails on the new record.
- A secondary gets one new record and one string per frame per player from the deserializer. It is small.
- Midnight: `Clock` subtracts `Today`, so `Total Seconds` drops by 86400 at local midnight. HAP and the sequence both
  jump then. Not in this plan. Not checked live.
- Clock quality: every peer needs the same OS clock (PTP). The sequence has the same limit today.
- Out of scope: the Studio still greys out Direction for a sequence (`VideoPlayer.TakesDirection`). That is its own
  commit, waiting for the go of the owner.
