# Plan: the Step modulator as a graph of bars

## Purpose

The operator at Dataland programs a sequence of values for one parameter before a show: for example the X of a layer that jumps to
eight places on the beat. During the show, the operator changes one step or the whole pattern while it plays. Today each step is a
`DragValue` row in a list with Add, Remove and Move: a pattern of 16 steps is 16 rows and many clicks. The new card shows all the steps
as bars in one graph, in the look of the curve editor, and each bar works as a `SliderCMiX`.

The mockup is `docs/ui-kit/mockups/step-sequencer.html`.

## References

- Bitwig, Steps modulator (the screenshot of the owner): Step Count 2 to 64, a fixed area where the bars get narrower, a drag that paints
  across the bars, Bipolar (-1 to 1), a right click menu (Copy, Paste, Generate), Reverse, Ping-pong.
- Elektron, parameter locks: one value per step, pages of 16 steps.
- Blender: a value field takes Shift for a fine drag and Ctrl for a snapped drag. CMiX does the same (`DragStepRules`).
- Pattern: the CMiX pattern of the Curve modulator, one value per editor. `GenericValue<Curve>` in Core, `CurveEdit` (the edit model of
  CMiX.UI), `CurveEditSync` (the bridge in the Studio), `EditorCurve` (the control), `CurveMath.TimeAt` (the math that the engine calls).
  The Step modulator copies this chain with the same roles.

## What the engine does today (read in the patches, 2026-12-18)

| Place | What it reads |
|---|---|
| `CMiX_ENGINE.Definitions.vl`, class `BeatStepModulator` (line 45363) | `BeatStepModulator.StepManager`, then `ManagerData`, a ForEach with `HardCast` and `GenericValue.Value` into a `Spread<Float32>`, then `Spread.GetSlice` with the cycle of `ComputeBeatInfos`, then the `Easing` node, then one `ModulatorOutputValue` "Value". |
| `CMiX_ENGINE.vl` lines 96 and 327, `dl_pm.vl` line 196 | `BeatStepModulator Create`, inside `If` regions with the condition False. They still compile and turn red. |
| Not read | `BeatSteps`, `CurrentStepIndex`, the "Gate" output, `Center`, `Width`, `Timing`. |
| Class lookup | `InstanceCreation` finds the engine class by the short name of the Core type. |
| Curve modulator (line 47429) | `ComputeBeatInfos`, `CurvePlayhead` (outputs Phase, Cycle, Length; reads `ITimedModulator.Timing`), `CurveMath.TimeAt(Curve, Phase)`, `Map (Range)` with `Range (Join Center Width)`, `ModulatorOutputValue` "Value". |

The output of every timed modulator is `Center + (v - 0.5) * Width`, with `v` from 0 to 1 (`Map (Range)` from 0 to 1 into the range of
Center and Width).

## Decisions for the owner

Each row has the default that the plan uses. A row is a question until the owner answers it.

| # | Question | Default | Reason |
|---|---|---|---|
| D1 | Name of the class | Decided: `StepModulator`, with a line in `LegacyTypeNames`. The owner repatches the engine. | The patch changes anyway, because `StepManager` goes. The LFO and the Random lost the word Beat in the same way. |
| D2 | Length of one step | Decided: `Timing` gives the length of one step, and the + and − of the Beat panel run 1/16 to 16 beats per step, as today: one step for each period of the beat, or for each `Seconds`. | The operator keeps the speed of today. |
| D3 | Number of steps | Decided: `StepCount` from 2 to 64. The pattern always holds 64 values. Fewer steps hide the values after the count and keep them. | As Bitwig. A smaller count never loses values. |
| D4 | Bipolar | Decided: a look only, and the map stays in VL with Center and Width. The bars grow from the middle line, and the tooltip shows -1 to 1. The stored value stays 0 to 1, and the output does not change. | The output already goes through Center and Width. Two ranges in the data give two paths for one result. |
| D5 | Plain drag on a bar | Decided: a drag up or down changes the pressed bar as a `SliderCMiX` does: no jump at the press, one pixel of move is one pixel of the bar, the cursor hides and comes back on the value. Shift is fine, Ctrl snaps to a tenth, a right press cancels. | The same hands as every value of CMiX. |
| D6 | Paint across the bars | Decided: Alt and drag: the cursor shows, and each bar under the cursor takes the height of the cursor. One undo step. | The plain drag is the slider rule (D5). The Bitwig guide does not say how Steps draws. Alt already bends a segment in the curve editor. |
| D7 | Click on a bar | Decided: makes it the active bar, with no outline. Under the graph, as the tools of the curve editor: Direction as icon toggles with no caption, then the value of the active bar and Steps, joined as X and Y. The caption of the value (the number only, or "Step n") is set in the running Studio. | As the X and Y fields under the curve editor. |
| D8 | Current step | Decided: the bar of the current step is lighter (`TextMutedBrush`). No playhead line and no dot. | The owner asked for it. |
| D9 | Direction | Decided: `StepDirection`: Forward, Backward, PingPong, Random. Shown as icon toggles. | As the mockup. |
| D10 | Random order | Decided: a fixed order from the cycle number, so a cycle always gives the same step. The light bar of the Studio follows the clock of the Studio (owner, 2026-12-18), as the playhead of the curve: it can differ from the step that the engine plays. | Today the engine picks with `Random (FromTo)`, and the Studio cannot show it. `IAnimatedDouble` has no loop count, and a tempo change restarts its phase (`BeatAnimations.cs` lines 89 and 131). |
| D11 | Icon of Random | Decided: `MaterialIconKind.Shuffle`, registered with `Icons.RegisterValues<StepDirection>`. No new icon key. | `RegisterValues` (`Icons.cs` line 153) makes the keys `StepDirection.Forward` and so on. |
| D12 | Gate output | Decided: removed. | The engine never reads it. |
| D13 | Labels of the bands | Decided: no labels on the step graph. The bands stay. | The owner does not need them here. |
| D14 | Folder of the shared graph parts | Decided: `CMiX.UI/Controls/Graphs`: `TimeGrid` moves there, with the new `GraphBands`. | A step graph is not a curve. |
| D15 | Keys of the editor | Decided: none in this plan. The menu holds Copy, Paste and the presets. Arrow keys are a later offer. | Keys need a shortcut scope and Preferences entries. |
| D16 | Default pattern | Decided: 16 steps, the preset "Ramp up". | A new card shows that it moves. |

## Reuse

The plan makes nothing that CMiX already has. The table names each part that the Step modulator uses, and what changes in it.

| Need | Part that exists | Change |
|---|---|---|
| Bands, labels, cell lines, band lines | `EditorCurve.DrawBandGrid`, `Bands`, `BandShape`, `DrawBandLabel`, `BandLabel` | Moved into the static class `GraphBands`. `EditorCurve.DrawBandGrid` calls it. The outline stays in `Render` of each control, drawn last (`EditorCurve.cs` line 450). |
| Length and bands of a graph | `TimeGrid` | Moved to `Graphs`. New factory `TimeGrid.Steps(count)`. |
| Drag of a value: cursor wrap, hide, cancel, undo handle | `DragGesture` (an `IModeTemporary`), `IDragTarget`, `ValueDragSource.BeginDrag` | A second named start for the Alt paint: the cursor stays shown, and the target gets positions, not moves (3.4). `Start` hides the cursor (`DragGesture.cs` line 46) and gives moves only (line 102). |
| Running value of a drag, snap, restore | `ValuePress.Begin`, `Move`, `Snap`, `Restore`; the move math and the Ctrl snap of `SliderCMiX` (lines 209 to 218); the cursor inset of `InsideTheTrack` (lines 260 to 280) | The four members move into `DragRun`, with `MoveAlong(move, length, minimum, maximum, modifiers)` and one shared inset clamp. `ValuePress` keeps its members by delegation. `SliderCMiX` and `EditorSteps` call `DragRun`. |
| Shift and Ctrl | `DragStepRules.FineFactorOf`, `DragStepRules.Snap` | `SnapStepsPerRange` (10) moves from `SliderCMiX` into `DragStepRules`. |
| Ctrl and the wheel | `WheelStepRules.IsStepFor`, `SignedStep` | `WheelStepsPerRange` (100) moves from `SliderCMiX` into `WheelStepRules`. |
| Look of a bar | The brushes of `Slider.axaml`: `SliderFillBrush`, `SurfaceInputBrush`, their Hover and Pressed brushes | None. |
| Menu: Reset, Copy, Paste, presets | `ValueMenu.FollowWithPresets`, `IValueText`, `IValuePresets` | None. |
| Key hints in the footer | `KeyHintSource.SetHints`; the own list of `EditorCurve` (lines 89 to 128) as the model | `EditorSteps` gets its own list: Drag change, Alt+Drag paint, Click select, Shift, Ctrl, Ctrl+Wheel, menu. `ValueKeyHints.Of` needs a `ValuePress` (`ValueKeyHints.cs` line 55). |
| Undo of a drag | `GenericValue<T>.BeginDrag` (`IDraggable`) | None. One drag is one undo step and one send. |
| Wire and project file of a record value | `GenericValue<Curve>` with MessagePack and `ProjectSerializer.Options` (`CurveJsonTests`) | None. `StepPattern` follows `Curve`. |
| Place in the loop, playhead of the card | `Timing`, `ITimedModulator.PlayheadAt`, `CurvePlayheadConverter` | New `Timing.LoopsAt`, from the clock of the Studio (D10). |
| Grid of the card from the timing | `CurveTimeGridConverter` | None. The step editor takes `TimeGrid.Steps` from the count. |
| Center and Width | `PanelCenterWidth` | None. |
| Timebase, Beat, Seconds | `PanelTiming` | None. |
| Easing | `Views/Tempo/Easing.axaml`, the engine `Easing` node | None. |
| Step count | `DragValueInteger` with `DragValueInlineCaption`, joined with the value of the active bar in a `UniformGridPositioned`, as X and Y of `EditorCurveValue`. Its `DataContext` is the `StepCount` value, as `dragValueSeconds` in `PanelTiming.axaml`, so its drag is one undo step on `StepCount`. | None. |
| Direction as icons | `ListBox` with `DataTemplateValueIcon` and no caption, docked left as the shape toggles of `EditorCurveValue`; `Icons.RegisterValues<TEnum>` (`StudioIcons.cs` line 81) | One `RegisterValues` call in `StudioIcons`. |
| Bipolar | `ToggleButtonCaptioned` | None. |
| Value of the active bar | `DragValue` with `DragValueInlineCaption`, as X and Y of `EditorCurveValue` | None. |
| Engine: playhead | `CurvePlayhead` VL node | None. |
| Engine: value | `CurveMath.TimeAt` style | New `StepPatternMath.ValueAt`, same style. |

## Design

### Core

```csharp
// Before
public class BeatStepModulator : TimedModulatorBase
{
    public BeatSteps BeatSteps { get; set; }
    public PrefabManager StepManager { get; set; }
}

// After
public class StepModulator : TimedModulatorBase, ITimedModulator
{
    public GenericValue<StepPattern> Steps { get; set; }
    public GenericValue<int> StepCount { get; set; }
    public GenericValue<StepDirection> Direction { get; set; }
    public GenericValue<bool> Bipolar { get; set; }
    public Timing Timing { get; set; }

    public double PlayheadAt(double elapsedMilliseconds) => ...;
}
```

| Type | Folder | Job |
|---|---|---|
| `StepPattern` (new record) | `CMiX.Core/Modulation/Modulators/Timed` | 64 floats from 0 to 1. Two patterns are equal when their values are equal, as `Curve`. |
| `StepPatternPresets` (new static) | same | Ramp up, Ramp down, Triangle, Alternate, Flat. As `CurvePresets.Time`. |
| `StepDirection` (new enum) | same | Forward, Backward, PingPong, Random. |
| `StepPatternMath` (new static) | same | `IndexAt(count, direction, cycle)` and `ValueAt(pattern, count, direction, cycle)`. The engine and the Studio call the same code. It clamps the count to 1 and to the length of the pattern: `GenericValue<int>` has no limits, and a count of 0 from a paste, a file or the wire would divide by 0. PingPong with 1 step gives 0. |
| `Timing.LoopsAt(beat, elapsed)` (new method) | `CMiX.Core/Tempo` | The number of whole loops since the last Resync, from the clock of the Studio. After a tempo change the light bar can jump by one step (D10). |

```csharp
// StepPatternMath, the order of the steps. Count n, cycle c from 0.
Forward:  c % n
Backward: n - 1 - c % n
PingPong: the loop 0, 1, ..., n-1, n-2, ..., 1 (period 2n - 2)
Random:   a hash of c, modulo n: the same on every peer
```

### CMiX.UI

| Type | Folder | Job |
|---|---|---|
| `GraphBands` (new static) | `Controls/Graphs` | `DrawBands` draws the bands, the cell lines and the band lines of a `TimeGrid` in a box. `DrawLabels` draws the labels. `EditorCurve` calls both, `EditorSteps` calls `DrawBands` only. |
| `TimeGrid` (moved) | `Controls/Graphs` | Gets `Steps(count)`. |
| `DragRun` (new) | `Values` | The running value of one drag: `Begin`, `Move`, `Snap`, `Restore`. |
| `StepsEdit` (new) | `Controls/Steps` | The values, the count and the active index of the editor, with `Changed`. As `CurveEdit`. |
| `EditorSteps` (new control) | `Controls/Steps` | Draws the graph and the bars, takes the drag, the paint and the wheel. As `EditorCurve`. |

```csharp
// Before, EditorCurve: the band code is in the control
internal void DrawBandGrid(...) { var bands = Bands(); ... }

// After, EditorCurve: Render does not change, the Value axis keeps its grid and diagonal
internal void DrawBandGrid(...) => GraphBands.DrawBands(this, context, box, Grid, curve.GridColumns, curve.GridRows, thickness);
// and GraphBands.DrawLabels(...)

// After, EditorSteps.Render: the bands, the bars, then the outline
GraphBands.DrawBands(this, context, box, Grid, 0, 0, thickness);
```

```csharp
// Before, SliderCMiX
private const double SnapStepsPerRange = 10;
SetCurrentValue(ValueProperty, _press.Snap(range / SnapStepsPerRange, Minimum, Maximum));

// After, SliderCMiX and EditorSteps
SetCurrentValue(ValueProperty, _press.Snap(range / DragStepRules.SnapStepsPerRange, Minimum, Maximum));
```

```csharp
// Before, ValuePress
private double _pressValue;
private double _runningValue;
public double Move(double move, double minimum, double maximum) { ... }

// After, ValuePress
private readonly DragRun _run = new();
public double Move(double move, double minimum, double maximum) => _run.Move(move, minimum, maximum);
```

```csharp
// Before, SliderCMiX
_press.Move(move / length * range * DragStepRules.FineFactorOf(modifiers), Minimum, Maximum)
// then the Ctrl snap branch

// After, SliderCMiX and EditorSteps
_run.MoveAlong(move, length, Minimum, Maximum, modifiers)
```

The look of a bar, drawn in `Render`:

| State | Column | Fill |
|---|---|---|
| Rest | none (the graph) | `SliderFillBrush` |
| Pointer over the column | `SurfaceInputHoverBrush` | `SliderFillHoverBrush` |
| Pressed | `SurfaceInputPressedBrush` | `SliderFillPressedBrush` |
| Current step | none | `TextMutedBrush` |
| Bipolar | the fill starts at the middle line, `OutlineInputBrush` | same brushes |

### Studio

| Type | Folder | Job |
|---|---|---|
| `StepsEditSync` (new) | `Editing` | Keeps `StepsEdit` and `GenericValue<StepPattern>` equal, and gives `BeginDrag`. As `CurveEditSync`. |
| `EditorStepsValue` (new view) | `Views/Modulation/Modulators/Timed`, next to its one user (`Views/Steps` fails `FolderWordsTests`: `Steps` is no folder of CMiX.Core) | `EditorSteps`, and under it one `DockPanel` as in `EditorCurveValue`: Direction docked left, then the value of the active bar and Steps. It copies `StepCount` into `StepsEdit`. |
| `StepModulator` (the view, renamed) | `Views/Modulation/Modulators/Timed` | The card. |

```xml
<!-- Before, BeatStepModulator.axaml -->
<Modulation:PanelBeat />
<ui:ListBoxEditable DataContext="{Binding StepManager}" ... />
<Views:Easing DataContext="{Binding Easing}" />

<!-- After, StepModulator.axaml -->
<Views:EditorStepsValue Value="{Binding Steps}" Count="{Binding StepCount}" Direction="{Binding Direction}" IsBipolar="{Binding Bipolar.Value}" Playhead="{MultiBinding CurvePlayhead ...}" />
<Modulation:PanelCenterWidth />
<Modulation:PanelTiming />
<ui:ToggleButtonCaptioned Caption="Bipolar" IsChecked="{Binding Bipolar.Value}" />
<Views:Easing DataContext="{Binding Easing}" />
```

## Names

| Name | Kept, changed or added | Reason |
|---|---|---|
| `BeatStepModulator` (Core and view) | Changed to `StepModulator` (D1) | It also runs in Seconds. A line in `LegacyTypeNames` opens the old model. |
| `BeatStepModulatorModel` | Changed to `StepModulatorModel` | Follows its class. |
| `BeatStep`, `BeatStepModel`, `BeatSteps`, `BeatStepsModel` | Removed | No other user. Their two lines in `LegacyTypeNames` go too. |
| `StepManager`, `BeatSteps` (members) | Removed | Replaced by `Steps`. |
| `Steps`, `StepCount`, `Direction`, `Bipolar`, `Timing` | Added | `Timing` and `Direction` are words of CMiX. `Steps` is the caption of today. |
| `StepPattern`, `StepPatternPreset`, `StepPatternPresets`, `StepPatternMath`, `StepDirection` | Added | The family of `Curve`, `CurvePresets`, `CurveMath`, `CurvePointShape`. Other candidates: `StepValues`, `StepSequence`. |
| `EditorSteps`, `StepsEdit`, `StepsEditSync`, `EditorStepsValue` | Added | The family of `EditorCurve`, `CurveEdit`, `CurveEditSync`, `EditorCurveValue`. |
| `GraphBands` | Added | Other candidates: `BandGrid`, `GraphBandGrid`. |
| `DragRun` | Added | Other candidates: `DragRunningValue`, `PressRun`. |
| `TimeGrid` | Kept, namespace changes to `CMiX.UI.Controls.Graphs` (D14) | |
| `DragGesture.StartWithCursor` | Added (3.4) | The paint start: the cursor stays shown, positions instead of moves. Other candidate: `StartPaint`. |

## Phases and steps

Complexity: 1 Sonnet subagent, 2 to 4 Opus subagent, 5 main agent. Each step is one commit. Tests run in tier 1 for each step.

### Phase 1. Shared parts, no visible change

| Step | Work | Cx | Proof |
|---|---|---|---|
| 1.1 | Move `TimeGrid` and its tests to `Controls/Graphs`. Fix the usings, with `CMiX.UI.Gallery/MainWindow.Curves.cs` line 15. | 1 | A build of the solution (the Gallery too). `TimeGridTests`, `EditorCurveTests`, `FolderTests`. |
| 1.2 | Make `GraphBands` from the band code of `EditorCurve`. `EditorCurve.DrawBandGrid` calls it; `Render` does not change (Design). The internal test hooks `Bands()` and `BandLabel()` stay on `EditorCurve` and call `GraphBands`. | 3 | `EditorCurveTests` (bands and labels) pass with no change. New `GraphBandsTests`: the band boxes and labels of a grid. Studio: the curve editor of a Curve modulator looks as before. |
| 1.3 | `TimeGrid.Steps(count)`: a band is always 4 steps (64 steps give 16 bands, the `DefaultMaxBands`). | 2 | `TimeGridTests`: 16 steps give 4 bands of 4 steps, 64 steps give 16 bands. |
| 1.4 | Move `SnapStepsPerRange` into `DragStepRules` and `WheelStepsPerRange` into `WheelStepRules`. | 1 | `SliderCMiXTests`, `DragStepRulesTests`. |
| 1.5 | Make `DragRun` from `ValuePress`, with `MoveAlong` and the inset clamp of `SliderCMiX` (Reuse). `SliderCMiX` calls them. | 2 | `SliderCMiXTests`, `DragValueTests`, `ValuePressTests`, new `DragRunTests`. |

### Phase 2. Core

| Step | Work | Cx | Proof |
|---|---|---|---|
| 2.1 | `StepPattern`, `StepPatternPresets`. A copy of `CurveJsonTests` proves JSON and MessagePack. | 2 | `StepPatternTests`. |
| 2.2 | `StepDirection`, `StepPatternMath`, with the clamp of the count. | 2 | `StepPatternMathTests`: each direction over 3 loops, count 2 and 64, the same random index twice, count 0, 1 and 65, a pattern shorter than 64. |
| 2.3 | `Timing.LoopsAt`, from the clock of the Studio (D10). | 2 | `TimingTests`: Beats and Seconds, before and after a Resync. |
| 2.4 | Rename `BeatStepModulator` to `StepModulator` (the rename steps of CLAUDE.md). The view keeps its content. Add the line `BeatStepModulatorModel` to `StepModulatorModel` in `LegacyTypeNames` in the same commit: else a saved project fails (`ControlModelJsonConverter.cs` line 68). | 3 | Build, `ModulatorTests`, `ControlModelJsonConverterTests`, `ViewModelToViewTemplate` finds the view. Studio: the add menu shows Step, the old card opens. |
| 2.5 | New members of `StepModulator` (Design). Remove `BeatSteps`, `StepManager`, `OnBeatPulse`, the Resync handler and the Gate output. Remove the four old types and their legacy lines. In the view, remove the `ListBoxEditable` and `PanelBeat` (they name `BeatStep` and `StepManager`, `BeatStepModulator.axaml` lines 17 to 28), in the same commit. `PlayheadAt` gives the middle of the current step. Update the tests that name the old members (list below). | 4 | `ModulatorTests`, `ITimedModulatorTests` (now true), `ResetTests`, `BeatAnimationsTests`, `ProjectWithEveryItem`, `ControlModelJsonConverterTests`, new `StepModulatorTests`: the index after 5 loops in each direction. The old card in the Studio is empty until phase 4: the steps of this phase and phase 3 go in one push. |

Tests that name the old members: `ModulatorTests` lines 22 and 152 to 164, `ITimedModulatorTests` line 29, `ResetTests` lines 100 to 108,
`ProjectWithEveryItem` lines 26 and 107, `CommandBindingTests` line 26 (the alias `ViewBeatStepModulator`) and lines 170 to 191, `PrefabManagerToReorderTargetConverterTests` line 47,
`BeatAnimationsTests` lines 100 to 145, `SelectionEchoTests` lines 19 to 92 (the kind `BeatStep` goes).

### Phase 3. The control

The Avalonia claims have proof today: `EditorCurve` is no value control and starts `DragGesture.Start(this, this, this, e)` (`EditorCurve.cs` line 747), and `EditorCurvePixelTests` reads the pixels of a `Render` on a headless window.

| Step | Work | Cx | Proof |
|---|---|---|---|
| 3.1 | `StepsEdit`. | 2 | `StepsEditTests`: set a value, paint a range, a count change keeps the values. |
| 3.2 | `EditorSteps`: measure with the aspect of the Time axis of the curve editor, draw with `GraphBands` and the bar brushes, the hover of the column, the current step. | 3 | `EditorStepsTests`: the box of each bar, the brush of a hovered column, the current bar. `SizeLiteralTests`. |
| 3.3 | The drag (D5) with `DragGesture`, `DragRun`, `DragStepRules`; the click (D7); Ctrl and the wheel; the own list of key hints (Reuse). | 4 | `EditorStepsTests`: a drag of half the height adds 0.5, Shift adds 0.05, Ctrl snaps to 0.1, a right press puts the value back, a click makes the bar active, the key hints of the idle and the drag. `PressRuleTests`. |
| 3.4 | Paint with Alt (D6), with `DragGesture.StartWithCursor` (Names). | 4 | `DragGestureTests`: the cursor stays shown, the target gets positions. `EditorStepsTests`: Alt and a drag over 4 bars sets the 4 bars; one drag handle; a right press puts the 4 bars back. `PressRuleTests`. |
| 3.5 | `IValueText` and `IValuePresets` with `ValueMenu`. | 2 | `EditorStepsTests`: copy and paste a pattern, load a preset. |

### Phase 4. Studio

| Step | Work | Cx | Proof |
|---|---|---|---|
| 4.1 | `StepsEditSync`. | 2 | `StepsEditSyncTests`: both directions, one drag is one undo step. |
| 4.2 | `EditorStepsValue`: it copies `StepCount` into `StepsEdit`; the Steps field binds the `StepCount` value (Reuse). | 3 | `EditorStepsValueTests`: a drag of Steps is one undo step on `StepCount`. `CommandBindingTests` for `ResetCommand`. `FolderWordsTests`, `OneTypePerFileTests`. |
| 4.3 | The card `StepModulator.axaml` (Design). `StudioIcons`: one `RegisterValues<StepDirection>` call (D11). | 3 | `StudioIconsTests`, `CommandBindingTests`, `SizeLiteralTests`, `StyleCopyTests`. Studio: the whole card. |
| 4.4 | The light bar of the editor: the card gives `PlayheadAt` (2.5) to `EditorSteps`, and the editor lights that bar. | 2 | `EditorStepsTests`: the playhead lights its bar. Studio: the light bar follows the beat. |

### Phase 5. Engine, by the owner

The main agent names each red node and its replacement. It writes no patch XML.

| Place | Today | After |
|---|---|---|
| `CMiX_ENGINE.Definitions.vl`, class `BeatStepModulator` | The class name, the ViewModel type `BeatStepModulator`, `StepManager`, `ManagerData`, the ForEach, `GetSlice` | Class name `StepModulator`, ViewModel type `StepModulator`. `CurvePlayhead` (TimedModulator: the modulator, Mode: Loop) gives Cycle. `StepPatternMath.ValueAt(Steps.Value, StepCount.Value, Direction.Value, Cycle)`. Then the `Easing` node as today, then `Map (Range)` with `Range (Join Center Width)`, as the Curve modulator. |
| `CMiX_ENGINE.vl` lines 96 and 327 | `BeatStepModulator Create` | `StepModulator Create` |
| `dl_pm.vl` line 196 (parent repository) | `BeatStepModulator Create` | `StepModulator Create`. The owner commits there. |

New in the engine: Center and Width now act on the Step modulator. A pattern of today with values outside 0 to 1 does not exist,
because the old project opens with the default pattern (D1).

### Phase 6. Documentation and end

| Step | Work | Cx | Proof |
|---|---|---|---|
| 6.1 | `docs/DEVELOPMENT.md`: a section "The Step modulator" after "The Curve modulator", and `GraphBands` in the section Curves. Fix line 564 (`BeatStepModulator` as the user of `ReorderTarget`) and line 1431 ("the Curve and the Beat Step"). | 1 | The links open. |
| 6.2 | The three suites, once. The retrospective. Ask to remove this plan and the mockup. | 5 | The counts. |

## What the owner checks in the Studio at the end

1. A new Step card shows 16 bars that rise, in the grey of a slider.
2. A drag on a bar moves it as a slider: Shift slow, Ctrl in tenths, a right press puts it back.
3. Alt and a drag paints the bars. Ctrl+Z undoes the whole stroke.
4. Steps from 16 to 4 and back to 16 keeps the values.
5. The light bar follows the beat in each Direction, on the clock of the Studio. The engine output steps on the beat of the engine.

## Fixes after the end discussion (owner, 2026-12-18)

| Step | Work | Cx | Proof |
|---|---|---|---|
| F1 | `ResetMenuTests`: the active bar field of the Step card has no reset, as X and Y of the curve editor. | 1 | `ResetMenuTests`. |
| F2 | Rename `CurvePlayheadConverter` to `TimedPlayheadConverter`, the key `CurvePlayhead` to `TimedPlayhead`. | 1 | `CurveModulatorViewTests`, `LFOModulatorViewTests`, `StepModulatorViewTests`. |
| F3 | `GraphFrame` in `Controls/Graphs`: the measure by aspect, the background, the corners of a fill at the edge (from `EditorSteps.CornersAt`, `GraphBands.BandShape` calls it). One row count `GraphBands.Rows`. `EditorSteps` draws the cell lines of its grid and the rows, as the curve editor. `ValueKeyHints.Dragging` shared. | 3 | `EditorCurveTests`, `EditorCurveGeometryTests`, `EditorCurvePixelTests`, `EditorStepsTests`, `GraphBandsTests`, new `GraphFrameTests`. |
| F4 | The active bar gets an outline in `OutlineActiveBrush`. The field keeps the number. | 2 | `EditorStepsTests`. |
| F5 | Both graphs draw their outline with one `BorderPositioned` with the theme `BorderOutlined` in their template. An editable graph lights on hover, a read-only graph does not. A probe test first: the border draws over `Render` and takes the hover of the graph. | 4 | The probe test, `EditorCurveTests`, `EditorStepsTests`, `CornerPixelTests`, `CornerRuleTests`. |
| F6 | One theme `ListBoxInlineIcons` (based on `ListBoxInline`, square items of `ControlHeightMD`). Direction uses it; the shape toggles of `EditorCurveValue` become a `ListBox` with it. | 3 | `EditorStepsValueTests`, `EditorCurveValueTests`, `StyleCopyTests`, `SizeLiteralTests`. |
