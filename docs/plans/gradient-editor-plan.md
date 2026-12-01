# EditorGradient: plan

The Blender Color Ramp as a CMiX.UI control, decided on 2026-12-01 (`docs/plans/gradient-editor-research.md`). The look
is `docs/ui-kit/mockups/uber-gradient.html`. Nothing is coded until the owner says go.

## Summary

One control, `EditorGradient`, in `CMiX.UI/Controls/Gradient/`. It edits a `GradientStops`, a class with a list of color
stops, and binds it through `Stops` and `ResetCommand`, as `SelectorColor` binds a color. Its parts are existing parts of the kit:
`ButtonIcon` for `+` and `-`, a `BorderPositioned` bar over `CheckerboardBrush`, a `ToggleButton` theme for the handles,
`DragValueInteger` and `DragValue` for the index and the position, `ToggleButtonColor` with the `ColorPickerFull` popup
for the color. Three phases, six steps. The Core value, the Threshold card and the engine bake are the next project.

## 1. What the analysis found

| Pattern | Where | What the control takes from it |
|---|---|---|
| A color is a hex text in a `GenericValue<string>` | `ThresholdModel.cs:15`, `SelectorColor.axaml:16-29` | each stop keeps its color as a hex text; the gradient itself is a class (decision of the owner) |
| `SelectorColor` opens `ColorPickerFull` in a `Popup` with `TogglePopup.Toggle` and `PopupFrame` | `CMiX.UI/Controls/ColorPicker/SelectorColor.axaml` | the color button of the active stop |
| `ToggleButtonColor`: two `BorderPositioned`, the alpha half over `CheckerboardBrush` | `Themes/Styles/Button.axaml:199-247` | the color button and the bar |
| `DragValue` with `Value`, `Minimum`, `Maximum`, `ResetCommand`, `ValueMenu.Follow` | `Controls/Number/DragValue.cs:20-340` | the index (`DragValueInteger`) and the position |
| The Reset menu: a `ResetCommand` styled property and `ValueMenu.Follow(this, ResetCommandProperty)`; `IValueText` for Copy and Paste | `Menus/ValueMenu.cs:124`, `ValueResetMenuTests.cs:152` | the control joins the menu the same way |
| A drag is a temporary mode: `DragNumeric` implements `IModeTemporary`, `PressEndsMode.StartTakingClick` | `Controls/Number/DragNumeric.cs`, `Interaction/PressEndsMode.cs` | the drag of a handle |
| `ListBoxEditable` has `ButtonIcon` add and remove buttons that invoke commands | `Controls/Collection/ListBoxEditable.axaml:20-50` | the `+` and `-` buttons |
| A new style file is a `ResourceInclude` in `CMiXTheme.axaml` | `Themes/CMiXTheme.axaml:39, 56` | `Gradient.axaml` |
| The tests of a control: headless, `TestWindow.Show`, `PointerInput`, `FakeMouse`; the rule tests scan every file | `CMiX.UI.Tests/Support`, `CMiX.Studio.Avalonia.Tests` | `EditorGradientTests`, the rows in `ValueResetMenuTests` |

## 2. The design

The value: a class, decided by the owner on 2026-12-01. `GradientStops` holds a list of `GradientStop` (Position 0 to 1,
Color as a hex text, the form every color of CMiX has) and the index of the active stop. In CMiX.UI the class lives in
`Controls/Gradient/` and the control binds it: `Stops`, `ActiveIndex`, and the methods `Add`, `AddBetween`, `Remove`,
`Move`, `SetColor`, `Reset`. It raises one `Changed` event for every edit, so the Core side can send one value change
per edit. The Core side (the `GenericValue` of a filter, its model, the JSON of the stops, the wire message and the undo
step) is the next project; it takes the same shape, so the card binds the Core object to the control by name, as
`SelectorColor` binds a `GenericValue<string>`. The default is black to white, two stops.

The control, `EditorGradient : TemplatedControl, IValueText, ICaptioned`:

| Property | Type | Job |
|---|---|---|
| `Stops` | `GradientStops`, TwoWay | the stops and the active index |
| `ResetCommand` | ICommand | the Reset menu, through `ValueMenu.Follow` |
| `Caption` | string | the caption of the section, as the other captioned controls |
| `ActiveIndex` | int | the active stop, from 0 |

The parts, from top to bottom, each one a row of the template, the gaps from the tokens:

1. `StackPanelIcons`: `ButtonIcon` Add, `ButtonIcon` Remove. The tools menu, the color mode and the interpolation come
   later (the decision of 2026-12-01).
2. The bar: a `BorderPositioned` with a `LinearGradientBrush` built from the stops over the `CheckerboardBrush`,
   `ControlHeightMD` high. Under its lower edge, a `Canvas` with one handle per stop: a `ToggleButton` with the theme
   `ToggleButtonGradientStop`, checked for the active stop, a dashed line above the active one.
3. The fields: `DragValueInteger` for the active index, `DragValue` with an inline caption `Pos`, 0 to 1.
4. The color: a `ToggleButtonColor` that opens `ColorPickerFull` in a popup, as `SelectorColor`, bound to the active stop.

The interactions:

- A press on a handle selects it. A drag on a handle moves it between its neighbours; the drag is a temporary mode
  (`DragGradientStop`, as `DragNumeric`): a left press outside commits, a right press cancels and gives the old position
  back.
- A press on the bar where no handle is adds a stop at that position, with the color of the gradient there, and selects it.
- `+` adds a stop between the active one and the one before it, as Blender. `-` and the Delete key remove the active
  stop. The first and the last stop stay: a gradient keeps two stops.
- A change in the fields or in the color picker writes the active stop into the `Gradient`. Every edit raises one
  `Changed`, so one undo step on the Core side.
- Reset gives the default back, black to white.

The class `GradientStops` is the state (renamed from `Gradient` on 2026-12-01: the class name clashed with its namespace `CMiX.UI.Controls.Gradient` and with the Core texture source `Gradient`): the control binds it; the tests test the class alone and the control through the
window.

## 3. Plan

Complexity: 1 Sonnet subagent, 2 to 4 Opus subagent, 5 the main agent. One commit per step; the build and the tests of
tier 1 pass at every commit. Tier 1 for every step: the tests of the step, `SizeLiteralTests`, `ColorLiteralTests`,
`StyleCopyTests`, `OneTypePerFileTests`. Builds and tests run in the scratch copy.

### Phase 1: the value

| Step | Goal | Files | Complexity | Test | Commit |
|---|---|---|---|---|---|
| 1.1 | `GradientStop` (Position, Color as a hex text) and `GradientStops`: the stops in the order of the position, two at least, `ActiveIndex`, `Add(position)` with the color of the gradient at that position (linear on encoded values), `AddBetween()`, `Remove()`, `Move(index, position)` that keeps the order, `SetColor(hex)`, `Reset()`, a `Changed` event, and `ColorAt(position)` | `CMiX.UI/Controls/Gradient/GradientStop.cs`, `GradientStops.cs`, `CMiX.UI.Tests/GradientStopsTests.cs` | 3 | `GradientStopsTests` | `Adds the gradient of color stops` |

### Phase 2: the control

| Step | Goal | Files | Complexity | Test | Owner checks | Commit |
|---|---|---|---|---|---|---|
| 2.1 | The theme: `Gradient.axaml` with the control theme of `EditorGradient` (the four rows), `ToggleButtonGradientStop` (the handle, `ControlHeightXS` wide, the dashed line when checked) and the bar; the include in `CMiXTheme.axaml`; a `GradientToBrushConverter` in the same folder that builds the `LinearGradientBrush` from the stops | `Themes/Styles/Gradient.axaml`, `Themes/CMiXTheme.axaml`, `Controls/Gradient/GradientToBrushConverter.cs` | 3 | `SizeLiteralTests`, `ColorLiteralTests`, `StyleCopyTests` | the look in the Gallery | `Adds the theme of the gradient editor` |
| 2.2 | `EditorGradient`: the properties, the state, the handles from the state, the `+` and `-` commands, the fields and the color popup bound to the active stop, `ValueMenu.Follow`, `IValueText` | `Controls/Gradient/EditorGradient.cs`, `EditorGradientTests.cs` | 4 | `EditorGradientTests`: select, add on the bar, add between, remove keeps two, the fields follow the active stop, the color writes the stop, Reset | the Gallery: add, remove, select, the color picker | `Adds the gradient editor` |
| 2.3 | The drag of a handle: `DragGradientStop` on `IModeTemporary` with `PressEndsMode`, a left press outside commits, a right press cancels | `Controls/Gradient/DragGradientStop.cs`, `EditorGradientTests.cs` | 3 | `EditorGradientTests` (the drag), `PressRuleTests` | a drag in the Gallery | `Adds the drag of a gradient stop` |
| 2.4 | The Reset menu rows of `EditorGradient` in `ValueResetMenuTests`; Delete removes the active stop | `CMiX.UI.Tests/ValueResetMenuTests.cs`, `EditorGradient.cs` | 2 | `ValueResetMenuTests` | the Reset menu in the Gallery | `Adds the gradient editor to the Reset menu test` |

### Phase 3: the Gallery

| Step | Goal | Files | Complexity | Commit |
|---|---|---|---|---|
| 3.1 | The control in the Gallery app, next to `SelectorColor` | `CMiX.UI.Gallery/...` | 1 | `Shows the gradient editor in the Gallery` |

### Out of scope: the next project

The Core side: the `Gradient` value of a filter with its model, the JSON of the stops, the wire message and the undo step; the Threshold card that shows `EditorGradient` bound to it; the engine class that bakes the strip on Input 2.

## 4. Questions for the owner

1. Answered 2026-12-01: the gradient is a class, `GradientStops` with a list of `GradientStop`, not a text.
2. Answered 2026-12-01: the name is `EditorGradient`, in `CMiX.UI/Controls/Gradient`.
3. Answered 2026-12-01: the first version has `+`, `-`, the handles, the index, `Pos` and the color. The tools menu and the RGB and Linear boxes come when a preset needs them.
