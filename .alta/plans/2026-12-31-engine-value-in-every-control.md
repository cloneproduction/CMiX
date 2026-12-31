---
title: Show the value of the engine in sliders, whole numbers and toggles
status: in-progress
created: 2026-12-31
summary: A modulated slider, whole number, toggle or held button shows the value that the engine plays, as the number field does today. The project does not change.
---

# Show the value of the engine in sliders, whole numbers and toggles

## Purpose

The operator at Dataland looks at a filter or a modifier during a show, to see what a modulator does. Today only a number field moves. A slider,
a whole number and a toggle stand still while the engine moves them, so the panel shows a wrong value.

Task: `w3rz`.

## How Bitwig does it

The current value of a modulated parameter stays visible in Bitwig. The knob also stays usable, because a modulation there is added to the value of the knob.
In CMiX the modulator replaces the value, and the control is read only. So CMiX needs one mark, not two: the control shows the value of the engine.
The guide does not say how a toggle or a whole number looks. For these two, the look is our own choice.

## What the owner sees

| Control | Today | After |
|---|---|---|
| Slider, as Opacity | The fill and the number stand still | The fill and the number move. Outside the limits, the fill stops at the end and the number shows the real value |
| Whole number, as Samples | The number stands still | The number changes |
| Toggle, as Visible or Play | Stays on or off | Lights up and goes dark with the engine. Play also changes its icon |
| Held button, as Do Seek | Stays dark | Lights up while the engine holds it |

With no message for 0.5 s, each control shows its stored value again, as the number field does. The mouse, copy, undo, the file and the sync use the stored value only.
No new color, no new token, no new text.

## Limits

- Of the modulators that the engine publishes, only the LFO has a whole number (`Cycles`) and an on or off (`Gate`). So a whole number and a toggle move only with an LFO.
- FFT, Tracking, VisitorData and the Redis modulators are not published (`docs/sync.md`). Their values stand still in each control, as today.
- The payload of `Cycles` and `Gate` is not checked with a running engine: vvvv did not run on 2026-12-31. The patch uses the same node as `Value`. The owner checks it in the Studio at steps 3 and 5.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| A value shown in place of the stored one | `DragValue.ShownValue` | Use the same name in `SliderCMiX`, `ToggleButtonCMiX` and `ButtonMomentary` |
| The loop that reads once per frame | The code inside `DragValueModulatable` | Move it into one part: it gets four uses |
| The reader | `ModulatorOutputReader.FloatOf` | Extend it: one method for the three kinds of value |

## Names

| Name | Change | Reason |
|---|---|---|
| `ModulatorOutputReader.FloatOf` | Becomes `ValueOf<T>` | A float reader refuses the bytes of an on or off. No patch uses the name |
| `ModulatorOutputFollower<T>` | New, in `Views/Modulation/Editors` | The family of `StreamFollower`. Other candidates: `ModulatorOutputLoop`, `ModulatedValueFollower` |
| `ShownValue` | Added to three controls | The name that `DragValue` has |
| `SliderCMiX.DisplayValue` | New | The number for the fill and the text, as `DisplayText` of `DragValue` |

## Steps

### Step 1. The reader reads each kind of value. Complexity 2 (done)
Files: `ModulatorOutputReader.cs`, `ModulatorOutputReaderTests.cs`, `DragValueModulatable.axaml.cs`.

```csharp
// Before
public float? FloatOf(Guid modulatorID, string outputName)
// After
public T? ValueOf<T>(Guid modulatorID, string outputName) where T : struct
```

Tests: a whole number, an on or off, and a wrong kind, each read two times. The tests of today keep their cases with the new name.
Commit: `Reads whole numbers and booleans from the outputs of the modulators`

### Step 2. The loop becomes a shared part. Complexity 3 (done)
Files: `ModulatorOutputFollower.cs` (new), `DragValueModulatable.axaml.cs`, a new test class. The look does not change.

```csharp
// Before: about 80 lines in DragValueModulatable
// After
public DragValueModulatable()
{
    InitializeComponent();
    new ModulatorOutputFollower<float>(this, played => dragValue.ShownValue = played);
}
```

The follower subscribes to its own control only. It leaves the value of the DataContext when the control leaves the window.
Proof: `DragValueModulatableTests` passes with no change.
Commit: `Moves the loop of the modulator outputs into ModulatorOutputFollower`

### Step 3. Whole numbers. Complexity 2 (done)
Files: `DragValueIntegerModulatable.axaml`, `DragValueIntegerModulatable.axaml.cs`, its tests. A vector of whole numbers uses the same control.
Also `Support/ModulatorOutputScreen.cs` (new, for tests only), `DragValueModulatableTests.cs` and `ModulatorOutputFollowerTests.cs`: this step is the third use of the same test setup.

```csharp
// After InitializeComponent()
new ModulatorOutputFollower<int>(this, played => dragValue.ShownValue = played);
```

The owner checks: a Blur with an LFO `Cycles` on Samples.
Commit: `Shows the number of the engine in a modulated whole number`

### Step 4. Sliders. Complexity 3 (done)
Files: `SliderCMiX.cs`, `Slider.axaml`, `SliderCMiXTests.cs`, `SliderModulatable.axaml`, `SliderModulatable.axaml.cs`, `SliderModulatableTests.cs`.

```xml
<!-- Before -->
<Setter Property="Value" Value="{TemplateBinding Value, Mode=TwoWay}" />
<!-- After -->
<Setter Property="Value" Value="{TemplateBinding DisplayValue}" />
```

```csharp
public double DisplayValue => ShownValue ?? Value;
```

The owner checks: an LFO on a slider from 0 to 1.
Commit: `Shows the value of the engine in a modulated slider`

### Step 5. Toggles and held buttons. Complexity 2 (done)
Files: `ToggleButtonCMiX.cs`, `ButtonMomentary.cs`, the `.axaml` and `.axaml.cs` of `ToggleButtonModulatable` and `ButtonMomentaryModulatable`, the two test classes of CMiX.UI.

```csharp
// Before, in ButtonMomentary
PseudoClasses.Set(":held", change.GetNewValue<bool>());
// After
PseudoClasses.Set(":held", ShownValue ?? Value);
```

`ToggleButtonCMiX` does the same with `:checked` and `:unchecked`. The two editors get tests in `Views/Modulation/Editors`, in the same commit.
The owner checks: an LFO `Gate` on Visible and on Play.
Commit: `Shows the state of the engine in a modulated toggle and a held button`

### Step 6. Documents. Complexity 1 (done)
Files: `docs/sync.md`, `ARCHITECTURE.md`, `docs/ui-library.md`. "A modulated number field" becomes "a modulated control".
Commit: `Documents the value of the engine in each modulated control`

### End
Once: the suites Core, UI and Studio. Then `build/structure-signs.ps1`.

## Table of cases

Steps 3, 4 and 5 write one test per row for their control.

| Case | The control shows | The stored value |
|---|---|---|
| Fresh message | The value of the engine | No change |
| A value outside the limits (slider) | The real number, the fill at its end | No change |
| No message for 0.5 s, then a message, two times | The stored value, then the engine | No change |
| No modulator | The stored value. It reads nothing | No change |
| The modulator is removed | The stored value at once | No change |
| Another DataContext | The engine for the new value | No change |
| The control leaves the window and comes back | It reads nothing, then the engine | No change |
| A fresh message, then undo, unsaved mark and sync | | No step, no mark, no message |

## Proof, in a scratch copy on 2026-12-31

- The slider: the fill and the text follow, stop at both ends, and come back. `Value` does not change.
- The toggle and the held button: the look follows. `IsChecked` and `Value` do not change.
- 123 tests of the sliders, the toggles and the held button pass with these changes.
- The bytes: a list with an on or off gives an exception to the float reader. A whole number does not.

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes | How a modulated control looks. See Sources |
| 2 | A library or a platform | No | A probe test proved the three controls |
| 3 | Published knowledge | No | No algorithm |
| 4 | The owner | No | The task asks for Bitwig only, and row 1 covers it |

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model and no default changes |
| 2 | Sync | No | The Studio only reads a channel that exists |
| 3 | VL patches | No | No name of a patch changes, and the owner patches nothing |
| 4 | The engine in a show | No | Only the Studio changes |
| 5 | A new shared part | No | The follower is in the Studio only. The controls of CMiX.UI get the property that `DragValue` has |

I advise no review.

## Sources

- [Bitwig, The Unified Modulation System](https://www.bitwig.com/userguide/latest/the_unified_modulation_system/): "Even the current value of a modulated parameter is visible".
  The plan takes this rule for each control.
- Not found: how Bitwig draws a modulated toggle or a modulated whole number.

## Questions for the owner

1. Go for the six steps? I advise yes.
