---
title: Show in the Studio that the engine sends no beat
status: done
created: 2026-12-31
summary: When vvvv stands still, the beat pads turn orange, the line of each modulator graph goes dim, and the footer says which engine is frozen. Nothing in the layout moves.
---

# Show in the Studio that the engine sends no beat

## Purpose

The operator at Dataland looks at a modulator or at the tempo during a show. When vvvv stands still, the lines and the beat go on with the clock
of the Studio, so the show looks alive. On 2026-12-30 this hid a stopped engine. The operator must see it in one second, where they look.

Task: `vjbv`. Mockup, approved by the owner on 2026-12-31: `docs/ui-kit/mockups/engine-stopped.html`.

## What the owner sees

| Place | Today | After |
|---|---|---|
| Beat pads | The lit pad is white | After 1 s with no beat, the lit pad and the flash of beat 1 are orange |
| Tooltip of the pads | `Resync: start the bar now` | `Resync`. With no beat, also an orange line: `No beat from the engine` |
| LFO, Curve and Step | The line and the light bar move in full colour | After 1 s with no beat, they move at half opacity |
| Footer | A line only for a lost engine | Also `DL-WALL-01 is frozen.`, about 5 to 9 s after the stop |
| BPM | The value of the Studio | No change |

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| Orange pads and flash | `PanelBeatPhase`, and the class `lost` of the flash in `PanelTempo` | Use it: the same class and the same `StatusWarningBrush` |
| Tooltip with an orange line | `TipContent` with its `Reason` | Use it |
| Dim line | `EditorCurve`, which draws its ghosts at `OpacityDimmed` | Extend it with one property |
| Dim light bar | `EditorSteps` | Extend it with the same property |
| Message in the footer | `Log`, and the lines for a lost engine in `NetworkStatus` | Extend it |

No new control, no new token, no new brush.

## How the Studio knows it

```
┌──────────────────────────────┐
│ Newest beat message of Redis │
└──────────────┬───────────────┘
               ▼
┌──────────────────────────────┐
│ Older than 1 s: beat is lost │
└──────────────┬───────────────┘
               ▼
┌──────────────────────────────┐
│ The beat clock of the Studio │
└───────┬──────────────┬───────┘
        ▼              ▼
┌──────────────┐ ┌─────────────┐
│ Beat pads    │ │ LFO, Curve, │
│ and tooltip  │ │ Step        │
└──────────────┘ └─────────────┘
```

The rule needs no memory of its own: `RedisLatestMessages` keeps the newest message, and a new `Start` forgets it. So "no message" and "an old
message" are two different facts already.

### Cases

| # | Case | Sign on the pads and the graphs | Why |
|---|---|---|---|
| 1 | No engine since the start of the Studio | No | There is no message |
| 2 | The engine plays | No | The message is fresh |
| 3 | No beat for less than 1 s | No | A short stop is not a fault |
| 4 | No beat for 1 s or more: frozen, closed or crashed | Yes | The message is old |
| 5 | The beat comes back | No, at the next tick | The message is fresh |
| 6 | Pause, and the engine runs | No | The engine sends its beat in each frame, also in Pause |
| 7 | Pause, and the engine stops | Yes | The message is old |
| 8 | Redis does not answer | Yes | No beat comes. The title bar says `Reconnecting` |
| 9 | Connect to another Redis with no engine | No | The new start forgets the message |
| 10 | The engine sends a bad number | No | Messages come. This is a fault of the patch, not a stop |
| 11 | The tempo changes while the beat is lost | Yes, it stays | The new beats of the storyboard take the state |

### The lines of the footer

| Change of an engine | Line |
|---|---|
| Running to Frozen | `A is frozen.` (warning) |
| Frozen to Running, Late or Other version | `A is back.` |
| Frozen to Lost | `A is lost.` (warning) |
| Lost to Frozen | `A is frozen.` (warning) |
| Any state to Unknown | No line. The last line stays the reference |

## Names

| Name | Where | Candidates |
|---|---|---|
| `AgeOf` | `EngineMessages`, `EngineMessageReader` | `AgeOf`, as `EngineLateness.AgeOf` |
| `IsLost` | `MasterBeatReader` | `IsLost` (taken, the word of `ClockSignal.Lost`), `HasStopped`, `IsSilent` |
| `IsEngineBeatLost` | `IAnimatedDouble`, `AnimatedDouble`, `BeatAnimations`, `MasterBeatTempo` | `IsEngineBeatLost` (taken), `IsBeatLost`, `HasNoEngineBeat` |
| `IsPlayheadDimmed` | `EditorCurve`, `EditorSteps` and their two value editors | `IsPlayheadDimmed` (taken, the word of `OpacityDimmed`), `IsPlayheadFaint` |
| `ResyncTip` | `MasterBeatTempo` | |
| `LoggedState` | `EngineRow`, in the place of `IsLossLogged` | |

No `.vl` file uses one of the changed types: `git grep` over `*.vl` finds none of them.

## Steps

> The steps 1 and 2 change CMiX.Foundation and CMiX.Core. vvvv builds this code again while it runs, and on 2026-12-30 the engine then stood still.
> Ask the owner to close vvvv before step 1.

- [x] **Step 0. Commit the plan and the mockup.** Complexity 1. Done: `bcc996e61`.
  Files: this plan, `docs/ui-kit/mockups/engine-stopped.html`, the file of the task `vjbv`.
  Commit: `Adds the plan and the mockup of a stopped engine`

- [x] **Step 1. The reader says that the beat is lost.** Complexity 2. Done: `37a7cc849`.
  Files: `EngineMessages.cs`, `EngineMessageReader.cs`, `MasterBeatReader.cs`, `EngineMessagesTests.cs`, `MasterBeatReaderTests.cs`.

  ```csharp
  // EngineMessages, after: new
  // The age of the newest message of a channel. Null when none came since the start.
  public TimeSpan? AgeOf(string name)

  // MasterBeatReader, after: new
  private static readonly TimeSpan LostAfter = TimeSpan.FromSeconds(1);

  // True when a beat came before, and none came for 1 s. False before the first beat.
  public bool IsLost() => _messages.AgeOf("beat") >= LostAfter;
  ```

  Tests: the cases 1 to 5, 9 and 10. Each stop runs two times.
  Commit: `Says when the beat of the engine is lost`

- [x] **Step 2. The beat clock of the Studio holds the state.** Complexity 3. Done: `7bcca4855`.
  Files: `IAnimatedDouble.cs`, `AnimatedDouble.cs`, `BeatAnimations.cs`, `FakeAnimatedDouble.cs`, `BeatAnimationsEngineTests.cs`.

  ```csharp
  // BeatAnimations.Tick, before
  _beats = _engineBeat.Beats() ?? BeatsAt(clockMilliseconds);

  // after
  var engineBeats = _engineBeat.Beats();
  _beats = engineBeats ?? BeatsAt(clockMilliseconds);
  IsEngineBeatLost = engineBeats is null && _engineBeat.IsLost();
  ```

  A change of `IsEngineBeatLost` gives the state to every beat, also to one that nothing observes. `MakeStoryBoard` gives it to each new beat.
  Tests: the cases 4 to 8 and 11. `Tick_WithEveryBeatObserved_ReadsTheEngineOnce` breaks, because it ticks with no message. It gets a beat first,
  and it then proves that a tick with a playing engine reads one time.
  Commit: `Gives the lost beat of the engine to the beats of the Studio`

- [x] **Step 3a. The playhead and the bars get their own classes.** Complexity 2. Added during the execution. Done: `b365ee0a5`.
  Why: step 3 makes `EditorCurve` (861 lines, ceiling 875) and `EditorSteps` (498 lines, ceiling 500) larger than `ClassSizeTests` permits.
  The test says: move a job into its own class. The ceilings stay as they are. No pixel changes.
  Files: `EditorCurve.cs`, `CurvePlayhead.cs` (new), `EditorSteps.cs`, `StepsBars.cs` (new).
  Names: `CurvePlayhead` (candidates: `CurvePlayheadDrawing`, `GraphPlayhead`) and `StepsBars` (candidates: `StepsBarDrawing`, `GraphBars`), as `GraphBands`.

  ```csharp
  // EditorCurve.Render, before
  DrawPlayhead(context, box, thickness);
  // after
  CurvePlayhead.Draw(this, context, box, thickness);

  // EditorSteps.Render, before
  DrawBars(context, box, thickness);
  // after
  StepsBars.Draw(this, context, box, thickness);
  ```

  Commit: `Moves the drawing of the playhead and of the bars into their own classes`

- [x] **Step 3. The two graphs can dim their playhead.** Complexity 3. Done: `348a4e97f`.
  Deviation: `CurvePlayhead` and `StepsBars` of step 3a hold the opacity. The bar at rest is under the light bar only while it is dimmed, so today's pixels stay.
  Files: `EditorCurve.cs`, `EditorSteps.cs`, `EditorCurveValue.axaml` and `.cs`, `EditorStepsValue.axaml` and `.cs`, `EditorCurveTests.cs`, `EditorStepsTests.cs`.

  ```csharp
  // EditorCurve.Render, before
  DrawPlayhead(context, box, thickness);

  // after
  using (context.PushOpacity(PlayheadOpacity()))
      DrawPlayhead(context, box, thickness);
  ```

  `PlayheadOpacity` is `OpacityDimmed` when `IsPlayheadDimmed` is true, else 1. `EditorSteps` draws the bar at rest, then the light bar above it with the same
  opacity. The property is false by default, so no other graph changes.
  Tests: the opacity on and off, two times, and a pixel of the light bar between the two colours.
  Commit: `Lets a graph dim its playhead`

- [x] **Step 4. The LFO, the Curve and the Step dim their line.** Complexity 2. Done: `fe95141c4`.
  Files: `LFOModulator.axaml`, `CurveModulator.axaml`, `StepModulator.axaml` and their three view tests.

  ```xml
  <!-- after: one new line on each graph -->
  IsPlayheadDimmed="{Binding AnimatedDouble.IsEngineBeatLost}"
  ```

  Tests: the graph of each view follows the state two times.
  Owner: stop vvvv with an LFO open. The line goes dim and moves on.
  Commit: `Dims the line of a modulator while the engine sends no beat`

- [x] **Step 5. The beat pads turn orange.** Complexity 2. Done: `883339dab`.
  Files: `MasterBeatTempo.cs`, `PanelBeatPhase.axaml`, `PanelTempo.axaml`, `MasterBeatTempoTests.cs`, `PanelTempoTests.cs`, `docs/sync.md`.

  ```xml
  <!-- PanelBeatPhase, after: new. Each pad gets Classes.lost="{Binding IsEngineBeatLost}" -->
  <Style Selector="Border.pad.lit.lost">
      <Setter Property="Background" Value="{DynamicResource StatusWarningBrush}" />
  </Style>
  ```

  `MasterBeatTempo` gets `BeatAnimations` in its constructor and passes `IsEngineBeatLost` on, because in Pause the pulse raises no event. Two tests build
  a `MasterBeatTempo` by hand and get the new parameter. The flash is orange for a lost clock signal or for a lost beat. The status row stays as it is, for a lost clock signal only.
  Tests: the brush of the lit pad and of the flash, on and off two times, also in Pause. The height of the strip does not change.
  Owner: the pads with vvvv stopped, then back.
  Deviation: the flash had its white brush on the element, so a style could never turn it orange, also not for a lost clock signal. The brush is now in a style, and both cases work.
  Commit: `Shows a lost beat of the engine on the beat pads`

- [x] **Step 6. The tooltip says why.** Complexity 2. Done: `5569774bb`.
  Files: `MasterBeatTempo.cs`, `PanelTempo.axaml`, `Texts.zh-Hans.resx`, `Texts.tr.resx`, `TipContent.cs` and `ToolTip.axaml` (comments), `docs/popups.md`, `PanelTempoTests.cs`.

  ```xml
  <!-- before -->
  ToolTip.Tip="{ui:Text 'Resync: start the bar now'}"
  <!-- after -->
  ToolTip.Tip="{Binding ResyncTip}"
  ```

  | Text | Chinese | Turkish |
  |---|---|---|
  | `Resync` | 重新对齐 | Yeniden hizala |
  | `No beat from the engine` | 没有来自渲染引擎的节拍 | Motordan vuruş gelmiyor |

  The old text goes away. The comments and `popups.md` say today that the orange line is only for a disabled control. They then say: why the control is disabled, or what is wrong now.
  Tests: the title and the orange line, on and off two times, and after a change of the language.
  Owner: the pointer over the pads, with and without the engine.
  Deviation: two more test files changed, `TextBindingTests.cs` (the list of the text bindings) and `PseudoLanguageTests.cs`.
  Commit: `Says in the tooltip of Resync that no beat comes`

- [x] **Step 7. The footer names a frozen engine.** Complexity 2. Done: `d01bb3ad7`.
  Files: `EngineRow.cs`, `NetworkStatus.cs`, `Texts.zh-Hans.resx`, `Texts.tr.resx`, `NetworkStatusTests.cs`, `docs/sync.md`.

  ```csharp
  // EngineRow, before
  internal bool IsLossLogged { get; set; }
  // after: the state of the last line of the Log. Running when no line waits for a return.
  internal EngineState LoggedState { get; set; } = EngineState.Running;
  ```

  | Text | Chinese | Turkish |
  |---|---|---|
  | `{0} is frozen.` | {0} 已卡死。 | {0} dondu. |

  Tests: one test per row of "The lines of the footer", two rounds each. The tests of today for a lost engine stay as they are.
  Owner: stop vvvv and wait 10 s with the Network panel closed. The footer says which engine is frozen.
  Not covered: a frozen engine that restarts before its old peer key ends gets a new line in the list. The Log then gets no `is back` line. Read in the code of `EngineList`, not tested.
  Commit: `Logs an engine that is frozen`

- [x] **End.** One time: the suites Foundation, Core, UI and Studio, then `build/structure-signs.ps1`. Then the task `vjbv` is complete.
  Done on a clean copy of `d01bb3ad7`: Foundation 213, Core 5886, UI 3418 and Studio 5702 passed, 0 failed, 35 skipped (Core 3, Studio 32).
  Structure signs: one warning, for `Views/Assets/Mesh` and `Views/Entities`. No file of this plan is there.

Each step runs the lines of `build/select-tier1-tests.ps1` for its files, and the tests named above.

## Research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes | How to show a stopped engine. One researcher ran on 2026-12-31 |
| 2 | A library or a platform | No | The plan uses `PushOpacity`, a style class and a tooltip. The tests of the steps 3, 5 and 6 prove them |
| 3 | Published knowledge | No | The rule compares one age with one limit |
| 4 | The owner | No | The owner asked for a mockup |

### Sources

- [Bitwig guide, Transport Area](https://bitwig.com/userguide/latest/the_window_menus_transport_area): with no audio engine, one button takes the place of the transport. So the sign belongs in the tempo strip.
- [Blender manual, Drivers panel](https://projects.blender.org/blender/blender-manual/raw/branch/main/manual/animation/drivers/drivers_panel.rst): a warning shows in the panel of the value. So the sign is next to what does not run.
- Not found: what the modulators of Bitwig do with the engine off. The dim line is our own choice, approved on the mockup.

## Review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model, no default and no preset file changes |
| 2 | Sync | No | No message, no key and no type on the wire changes. Step 1 reads the age of a message that is there already |
| 3 | VL patches | No | No `.vl` file uses a changed name |
| 4 | The engine in a show | No | Only the Studio reads the beat. The engine never calls `Attach` of `EngineMessages` |
| 5 | A new shared part | No | Two graphs get one property that is off by default |

I advise no review.

## Not in this plan

- A modulated number field goes back to its stored value after 0.5 s, as today.
- The Random modulator has no graph, so it gets no sign of its own.

## Questions for the owner

1. Go for this plan? My advice: yes, in one phase, with vvvv closed during the steps 1 and 2.
