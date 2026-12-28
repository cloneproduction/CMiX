# Plan: Seconds, Step and Once follow the engine

## Purpose

The operator at Dataland tunes a modulator during a show and looks at its graph and at the picture. The line of an LFO in
Seconds, the light bar of a Step and the line of a Curve in Once must be at the place that the engine plays.

## What the owner sees

One case: an LFO in Seconds on `Time` of a Bubble Noise.

| Case | The line on the graph |
|---|---|
| Engine connected | At the place that the engine plays. The line and `Time` agree |
| Pause | The line and `Time` hold. This needs step A.3 of the patch: today `Time` goes on in Seconds |
| Engine closed | The line goes on from its place, with no jump and no stop |
| Engine back | The line goes to the place of the engine |
| Resync, or Trigger of a Curve | The line starts, goes back to the old place for some frames, then starts with the engine |

```
BEFORE                              AFTER
┌──────────────┐ ┌──────────────┐   ┌──────────────────────┐
│ Engine: LFO  │ │ Studio clock │   │ Engine: LFO          │
│ in Seconds   │ │              │   │ in Seconds           │
└──────┬───────┘ └──────┬───────┘   └───┬──────────────┬───┘
       ▼                ▼               ▼              ▼
┌──────────────┐ ┌──────────────┐   ┌────────┐ ┌──────────────┐
│ Value        │ │ Line in the  │   │ Value  │ │ Playhead     │
└──────┬───────┘ │ graph        │   └───┬────┘ └──────┬───────┘
       ▼         └──────────────┘       ▼             ▼
┌──────────────┐                    ┌────────┐ ┌──────────────┐
│ `Time`       │                    │ `Time` │ │ Line in the  │
└──────────────┘                    └────────┘ │ graph        │
                                               └──────────────┘
```

## What was found in the patch

1. All four modulators use one node, `CurvePlayhead`. It has the place in the loop (`Phase`) and the number of loops (`Cycle`).
2. The LFO holds `CurvePlayhead` outside its output regions, and has three outputs. The Curve and the Step hold it inside the
   region of `Value`, so no other output can read it.
3. The `Sync` patch publishes every output of a modulator. A new output needs no change there.
4. The Studio already listens to all the outputs of the modulators.
5. The Random has no graph, so it needs no patch change.
6. **A fault: a Curve in Once ends at the wrong end.** The place at the end is 1. The node `Frac` after it makes 0 of 1. So
   before the first Trigger and after the run, the engine plays the start of the curve. The Studio shows the end.
   Measured with the `Frac` of `VL.CoreLib`: 0.999 gives 0.999, 1 gives 0. Not seen live. You see it only when the two ends of
   the curve have different heights.
7. **A difference: Pause does not hold Seconds and Once in the engine.** The Pause pin of the `LFO` node has no link, and
   the `Stopwatch` is always on. The Studio holds every line in Pause.

## Decisions

1. **One new output, `Playhead`, on the LFO, the Curve and the Step.** It is a list of two `Float64` numbers: the place in the loop
   and the number of loops. A `Float32` counts loops wrong after 16 777 216 loops: about 6 days for the shortest beat loop. It uses the channel of the outputs, so there is no new C# node and no new subscription.
2. **Not in the list of outputs in the Studio.** The user cannot assign a value to it.
3. **The Studio keeps its own clock.** The message only says when the loop started, on the clock of the Studio. The line
   always runs from that start. So the line does not stop when the messages stop. Pattern: as the beat clock, a clock that
   follows a source and runs free without it. Reference: Ableton Link.
4. **In Beats only the Step uses the message.** The LFO and the Curve in Loop already follow the beat of the engine. The Step
   takes only the difference between its number and the beats, as a whole number. So the light bar stays on the beat.
5. **The place before the Phase knob.** The Studio adds the Phase itself, so the line follows the knob with no delay. The engine
   counts its loops after the knob, so the number of loops is exact only with a Phase of 0. Only the Step uses it, and it has no knob.
6. **In Pause the age of the message does not count,** as for the beat clock.
7. **Nothing goes into the project.** No undo step, no save. `SyncProtocol.Version` does not change. An engine without the new
   output sends no place, and the Studio runs as today.

## Names

| Name | Kind | Place | Reason |
|---|---|---|---|
| `Playhead` | new output in the patch, new output pin of `CurvePlayhead` | the patch | The word of the graph: `EditorCurve.Playhead` |
| `ModulatorPlayhead` | new record: `Phase`, `Cycle`, `AgeMilliseconds` | `CMiX.Core/Modulation` | What the reader returns |
| `ModulatorOutputReader.PlayheadOf` | new member | stays | Next to `FloatOf`. The class also gets the `TimeProvider`, for the age. It decodes a list of `double`, which also reads the `Float32` of today |
| `TimedModulatorBase.TimeSinceStart` | new protected member | stays | The time since the loop started: from the engine, else since the last Resync |
| `Timing.LoopPhaseAt`, `Timing.LoopsAt` | the second parameter becomes `millisecondsSinceStart` | stay | The start is no longer always the Resync. `TimeSinceResync` goes away |
| `ILatestMessages`, `EngineMessages`, `ModulatorOutputReader` | keep their names | registered in `AddCMiXCore`, not in `AddCMiXStudio` | The modulators are in Core and take the reader in their constructor |
| The constructors of the six timed modulator classes | get a `ModulatorOutputReader` | stay | |

The engine makes the same modulators, so it also gets a reader. It never attaches it, so it opens no connection:
`RedisLatestMessages` connects only in `Start`, and only `EngineMessages.Attach` leads to `Start`.

## The code, before and after

`TimedModulatorBase.cs`, new

```csharp
// The time since the first loop started: from the engine, else from its last place, else since the last Resync.
protected double TimeSinceStart(double elapsedMilliseconds)
{
    TakeStart(elapsedMilliseconds);
    var start = ResyncMilliseconds;
    if (_startTakenAt > start)
        start = _startMilliseconds;

    return Math.Max(0, elapsedMilliseconds - start);
}
```

`TakeStart` reads the playhead, only in Seconds. When there is one:

```csharp
_startMilliseconds = elapsedMilliseconds - playhead.AgeMilliseconds - (playhead.Cycle + playhead.Phase) * length;
_startTakenAt = elapsedMilliseconds;
```

`LFOModulator.cs`, `RandomModulator.cs`, `CurveModulator.cs` in Loop

```csharp
// before
Timing.LoopPhaseAt(AnimatedDouble, elapsedMilliseconds)
// after
Timing.LoopPhaseAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds))
```

`StepModulator.cs`

```csharp
// before
var cycle = Timing.LoopsAt(AnimatedDouble, elapsedMilliseconds);
// after, in Seconds
var cycle = Timing.LoopsAt(AnimatedDouble, TimeSinceStart(elapsedMilliseconds));
// after, in Beats: the offset is the loops of the engine minus the loops of the beat, rounded. A Resync sets it to 0.
var cycle = AnimatedDouble.Loops + _cycleOffset;
```

`CurveModulator.cs` in Once

```csharp
// before
if (double.IsNaN(_playStartMilliseconds))
    return 1;
// after
if (EnginePlayhead() is { } playhead)
    _playStartMilliseconds = elapsedMilliseconds - playhead.AgeMilliseconds - playhead.Phase * length;

if (double.IsNaN(_playStartMilliseconds))
    return 1;
```

## The patch: what the owner does

In `CMiX_ENGINE.Definitions.vl`, category `Modulation > Modulators`. Save a copy first.

**A. `CurvePlayhead`**, one time for all the modulators

1. The end of Once: change two IOBoxes from 1 to 0.9999. One is `Maximum` of `Clamp`, the other goes into the `Switch` after
   the `FlipFlop`.
2. The new output `Playhead`: `Cons` with two inputs, then an output pin. The first input is the output of the last `Switch`,
   before the `+` of `Offset`. The second is `Value` of `Counter`, through `ToFloat64`. The first goes
   through `ToFloat64` too.
3. Pause (question 1): `IsPaused` of the `BeatInfos` goes to `Pause` of the `LFO` node, and through `NOT` to
   `Enabled` of the `Stopwatch`.

```
┌──────────────────┐ ┌──────────────────┐
│ last Switch      │ │ Counter          │
└────────┬─────────┘ └────────┬─────────┘
         ▼                    ▼
┌──────────────────┐ ┌──────────────────┐
│ ToFloat64        │ │ ToFloat64        │
└────────┬─────────┘ └────────┬─────────┘
         ▼                    ▼
┌───────────────────────────────────────┐
│ Cons                                  │
└───────────────────┬───────────────────┘
                    ▼
┌───────────────────────────────────────┐
│ output pin Playhead                   │
└───────────────────────────────────────┘
```

**B. `LFOModulator`**: copy the region of the output `Cycles`. Change its name to `Playhead`. Link `Playhead` of `CurvePlayhead` into
it. Link its output to a fourth input of `Cons (IModulatorOutput)`.

**C. `StepModulator`**: move `CurvePlayhead` out of the region of `Value`, as in the LFO. Its links to the region stay. Then do B.

**D. `CurveModulator`**: as C. Move `Play`, `Click`, `HoldLatest`, `Mode` and its `Value` out too, because they feed
`CurvePlayhead`. It is also inside a `Repeat`: after the move, all the slices share one playhead.
This can change the picture: today a slice that is added later starts its own loop. The LFO already shares one.

`dl_pm.vl` uses an older engine. It sends no place until it uses the new engine.

## Failure cases

| Case | What happens | The next call | Proof |
|---|---|---|---|
| The engine closes | The line goes on from its place | The first message aligns it | Trial, two rounds, LFO, Random, Curve |
| The engine closes, Step in Beats | The light bar goes on from its number, on the beat | The same | Trial, two rounds |
| The engine closes in the middle of a Once | The line runs to the end and holds | The next message aligns it | Trial, two rounds |
| A message comes just before or after a new step | The step is the step of the beat | The same | Trial: 3000 messages with an age of 0 to 16 ms, no wrong step |
| Resync with no engine | The loop starts at 0 | The first message aligns it | Trial |
| Resync or Trigger with the engine | The start, then the old place for some frames | The first message after it is right | Step 1.2 and 1.4, two rounds |
| Pause | The line holds, also when a new message comes | The same | Trial, two messages |
| Many loops with no Resync | The step stays right | The same | Trial, up to 2 000 000 001 loops |
| Seconds changes with no engine | The line can jump, as today | It goes on at the new length | By reading |
| A list with one number, a place outside 0 to 1, not a number | No message: the line goes on | The next good message aligns it | Step 1.1, two rounds |
| An engine without the new output | As a closed engine | The same | The tests of today stay green |

**Trial on 2026-12-27**, in a scratch copy, with fake messages: 204 of 211 tests passed. The other 7
are tests of `Timing` and fail as expected: they give a Resync to `Timing`, and that rule moves to the modulators. The object graph
builds with the three classes in `AddCMiXCore`.

**Not proved:** the patch, the drawing in the Studio, and the load: each LFO, Curve and Step sends one more message per frame.
The other engines apply an output 2.5 frames late, so the line can be that much before their picture.

## Phases and steps

### Phase 1: the Studio

| Step | Complexity | Work | The proof |
|---|---|---|---|
| 1.1 | 2 | `PlayheadOf` and `ModulatorPlayhead`. Commit: `Reads the playhead of a modulator of the engine` | `ModulatorOutputReaderTests` |
| 1.2 | 3 | The three registrations in `AddCMiXCore`, the constructors, `TimeSinceStart`, `Timing`. Also the Step in Seconds, because `Timing` no longer knows the Resync. Commit: `Aligns the modulators in Seconds to the engine` | Tests of the LFO, the Curve and the Step |
| 1.3 | 3 | The Step in Beats. Commit: `Aligns the step number to the engine` | `StepModulatorTests` |
| 1.4 | 2 | The Curve in Once. Commit: `Aligns the curve in Once to the engine` | `CurveModulatorTests` |

Tests of 1.1:

- `PlayheadOf_AFreshMessage_IsItsPhaseItsCycleAndItsAge`
- `PlayheadOf_ManyLoops_IsTheExactCycle`, above 16 777 216
- `PlayheadOf_ABadList_IsNullUntilTheNextMessage`, for each bad list of the table, two rounds

Tests of 1.2, for the LFO, the Curve in Loop and the Step. The Random has no graph, so it only keeps its Resync test:

- `PlayheadAt_SecondsAfterTheEngineStopsAndComesBack_GoesOnThenAligns`, two rounds
- `PlayheadAt_SecondsAfterAResyncWithNoEngine_StartsAtZero`
- `PlayheadAt_SecondsAfterAResyncWithTheEngine_EndsAtTheNewPlace`, the old place first, two rounds
- `PlayheadAt_BeatsWithTheEngine_IsThePhaseOfTheBeat`, not for the Step
- `PlayheadAt_InPause_AddsNoAge`, two messages
- `Create_AModulatorInTheEngine_StartsNoMessages`
- The Resync tests of `TimingTests` move to the modulators

Tests of 1.3:

- `PlayheadAt_BeatsWithTheEngine_IsTheStepOfTheEngine`, then the engine stops, two rounds
- `PlayheadAt_BeatsAtTheEdgeOfAStep_ChangesWithTheBeat`
- `PlayheadAt_BeatsAfterAResyncWithNoEngine_IsTheFirstStep`

Tests of 1.4:

- `PlayheadAt_OnceWithTheEngine_RunsFromThePlaceOfTheEngineToTheEnd`, two rounds
- `Play_WithTheEngine_EndsAtTheNewRun`, the old place first, two rounds

### Phase 2: the engine

| Step | Who | Work | The owner checks |
|---|---|---|---|
| 2.1 | owner | A and B of the patch | LFO in Seconds on `Time`: `Time` is lowest when the line is at the bottom. Close and start the engine |
| 2.2 | owner | C of the patch | Step in Beats and in Seconds: the light bar is on the bar that `Time` shows |
| 2.3 | owner | D of the patch | Curve in Once, ends at different heights: `Time` follows the line and holds at the end of the curve |

After 2.1, I listen on Redis, read only, to see that the place arrives.

### Phase 3: the documents

| Step | Complexity | Work |
|---|---|---|
| 3.1 | 1 | `docs/sync.md`: the output `Playhead`, and a reader that a modulator uses is registered in `AddCMiXCore`. `docs/DEVELOPMENT.md`: the Curve, the Step, the beat clock, `Timing`. Commit: `Documents the playheads of the engine` |

End: one run of Core and Studio. No push without a yes of the owner. Then this file is removed.

## Answers of the owner, 2026-12-27

1. **Pause** also holds the modulators in Seconds and the Curve in Once in the picture: yes, so step A.3 is part of the patch.
2. **The name of the output** is `Playhead`, the word of the graph. The owner said go with no other name.
