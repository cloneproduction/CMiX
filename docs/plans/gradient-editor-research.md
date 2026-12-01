# Gradient editor: research and proposal for CMiX.UI

Research of 2026-12-01 for the Gradient pin of the uber shaders (`docs/plans/texturefx-uber-plan.md`, section 1, the
decision "Gradient" of the report). The mockup is `docs/ui-kit/mockups/uber-gradient.html`. Nothing is coded.

## Conclusion

Every tool has the same shape: a horizontal bar that shows the gradient, handles for the stops, and the fields of the
selected stop under the bar. The selected stop is bound to the fields: a click on a handle fills the fields, a change in
the fields moves or recolors the handle. CMiX takes the Blender shape: one row of stops with the alpha inside the color,
`+` and `-`, Position and Color of the active stop. No existing Avalonia control does this; CMiX.UI gets its own,
`EditorGradient`.

## Decision of the owner, 2026-12-01

CMiX gets the Blender Color Ramp. In the first version: the bar, the handles with the active one marked, `+`, `-`, the
Position and the Color with alpha of the active stop, a click on the bar to add, a drag to move, Delete to remove, Reset
to black and white. In a later version, when a preset needs it: the Tools menu (Flip, Distribute, Eyedropper), the
Interpolation modes (Linear, Ease, B-Spline, Cardinal, Constant) and the Color Mode (RGB, HSV, HSL). The interpolation of
the first version is linear on encoded values. The control is `EditorGradient` in CMiX.UI; it belongs to the next
project, the CMiX integration of the uber shaders.

## 1. How the tools do it

| Tool | The bar and the stops | Select, add, move, remove | Fields of the active stop | Alpha | Default |
|---|---|---|---|---|---|
| Blender, Color Ramp | one bar; the handles on the bar, the active one marked with a dashed line | click a handle; `+` adds a stop between the active one and the one before; Ctrl click on the bar adds; drag moves; `-` removes | the index of the active stop, Position, Color with alpha | in the color of the stop | two stops |
| Blender, more | | a Tools menu: Flip, Distribute from left, Distribute evenly, Eyedropper, Reset | Color Mode (RGB, HSV, HSL with the hue direction), Interpolation (Linear, Ease, B-Spline, Cardinal, Constant) | | |
| Figma | one bar in the color picker | click a handle; click on the bar or `+` adds; drag moves; Delete or `-` removes | the color picker of the stop | in the color | two stops |
| Photoshop Elements | one bar; the color stops under it, the opacity stops above it, a midpoint diamond between two stops | click a stop; click under or above the bar adds; drag moves; drag off the bar or Delete removes | Color (a swatch that opens the picker), Opacity, Location in percent, the midpoint | a second row of stops, apart from the colors | two stops, with presets |
| Unity, Gradient Editor | one bar; the color ticks under it, the alpha ticks above it | click a tick; click near the bottom or the top of the bar adds; drag moves; drag off removes | double click a color tick or click the color bar opens the picker; drag the alpha value | a second row of ticks | two keys, a Mode property for the interpolation |
| Fusion, Background | one bar in the Color tab; the two default stops set the start and the end color | the bar selects its colors | a menu for the color space of the interpolation | not read | two stops |

Sources: the Blender manual page "Color Ramp Widget" (read in full), the Figma help "Use gradients as a fill or stroke",
the Photoshop Elements help "Gradients" (the full Photoshop page could not be read), the Unity 3.5 manual "Gradient
Editor" (2011; the current Gradient class keeps color keys and alpha keys apart, with a time from 0 to 1 and a mode for
the interpolation), the Fusion 18 manual on a mirror (partial). Unreal and DaVinci Resolve could not be read.

Two families:

- One row, alpha in the color: Blender, Figma, Fusion. Fewer handles, one picker. Good for a card.
- Two rows, alpha apart: Photoshop, Unity. More control of the fade, more handles, two pickers.

## 2. Existing Avalonia controls

- The official `ColorPicker` and `ColorView` (Avalonia.Controls.ColorPicker) edit one color: a spectrum, a palette and
  component sliders. No gradient stops. `ColorSlider` is a building block.
- `GradientStop` of Avalonia is a brush part: `Color` and `Offset` 0 to 1. It is the natural model of a stop.
- `Svg.Editor.Avalonia` (Svg.Skia, MIT, wieslawsoltes) has a `GradientStopsEditorView` inside its SVG editor, tied to
  its dialogs and result models. Not a standalone control; a reference for the code, not a dependency.
- No other Avalonia gradient editor was found. CMiX.UI writes its own.

## 3. Proposal for CMiX.UI

The control `EditorGradient`, kind first (Editor is a CMiX kind), in `CMiX.UI/Controls/Gradient/` (the folder of its
job, with its rules and its converter). It follows the Blender shape:

| Part | What it is | Kit part |
|---|---|---|
| The bar | the gradient over the checkerboard, `ControlHeightMD` high, a `BorderPositioned` | the strip of the mockup |
| The handles | one thumb per stop under the bar, at its position; the active one in `AccentBrush` | a small `ToggleButton` |
| The row of the active stop | `ToggleButtonColor` (opens the existing color picker popup), `DragValue` Position 0 to 1, `+` and `-` | existing controls |
| The gaps | `SpacingXS` between the bar and the row, as the parent sets | tokens |

Interactions, as Blender and Figma:

- A click on a handle selects it. The row shows its color and its position.
- A drag on a handle moves it; the stops keep their order.
- A click on the bar where no handle is adds a stop at that position, with the color the gradient has there.
- `+` adds a stop between the active one and the one before it. `-` and the Delete key remove the active stop. The
  first and the last stop cannot go; a gradient has two stops at least.
- A double click on a handle opens the color picker, as the button does.
- The Reset menu of the value gives back the default, black to white.
- No interpolation mode and no color mode now: the stops interpolate linear on encoded values, by the color space
  decision. A mode comes when a preset needs it.

The value: `Gradient`, a list of `GradientStop` (Position 0 to 1, Color with alpha) and the index of the active stop,
as a `...Value` with a `ResetCommand`, so the Reset menu and the undo work as for a color. The engine of the next project
bakes the stops into the 256 by 1 strip on Input 2 and connects it; a document of vvvv alone uses a Gradient node.

The mockup `uber-gradient.html` already shows this shape. It lacks the click on the bar and the drag, which a mockup
cannot show.

Tests when it is built: `EditorGradientTests` in CMiX.UI.Tests (select, add between, add on the bar, move keeps the
order, remove keeps two stops, Reset), `ValueResetMenuTests` for the Reset menu, `SizeLiteralTests`.
