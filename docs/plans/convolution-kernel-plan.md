# Convolution with a kernel list

## Purpose

The operator at Dataland puts Convolution on a layer to sharpen it, soften it, find its edges or emboss it, and fades
the effect in and out during a show. Today the card shows nine numbers in Row0, Row1 and Row2: no name says what they
do, and a fade between two looks is not possible. A kernel list and one Amount make the filter usable live. The raw grid
stays for the expert, under Custom.

## Findings

- `CMiXConvolution_TextureFX.sdsl` weights nine taps with the pins `Row0`, `Row1` and `Row2`, then `Normalize` and
  `Bias`. The default grid (0,0,0 / 0,1,0 / 0,0,0) gives the exact input.
- `ConvolutionModel` sets the grid (0,1,0 / 1,-3,1 / 0,1,0), the kernel of the old node. `ConvolutionPresets` has
  Convolution, HighPass, Sharpen3x3 and Emboss: each is a grid of nine numbers.
- The patch links the floats of `Bindables` by their order (Decons of `ModulatableFloats`). A new float changes the
  order, so the owner links the pins again.
- `EnumMatchConverter` shows a part for one value of an enum (`LightSettings.axaml:28`). `CMiXTurn` turns a vector by
  cycles.
- Blender: the Filter node of the compositor has a list (Soften, Box Sharpen, Diamond Sharpen, Laplace, Sobel, Prewitt,
  Kirsch, Shadow) and one Factor. The user never types the grid.

## Design

```hlsl
// today
float3 row0 = Row0.Compute();   // nine numbers, always

// new
[EnumType("CMiX.Shaders.ConvolutionKernel, CMiX.Core")]
int Kernel;                      // Custom reads Row0 to Row2, the other values use a fixed grid
compose ComputeFloat Amount;     // 0 gives the exact input, 1 the full kernel
compose ComputeFloat Angle;      // turns the nine tap places, in cycles
...
return lerp(src, result, Amount);
```

| Kernel | Grid | Sum |
|---|---|---|
| Custom | Row0, Row1, Row2 | any |
| Sharpen | 0 -1 0 / -1 5 -1 / 0 -1 0 | 1 |
| Soften | 1 2 1 / 2 4 2 / 1 2 1, divided by 16 | 1 |
| Edge | -1 -1 -1 / -1 8 -1 / -1 -1 -1 | 0 |
| HighPass | -0.5 -0.5 -0.5 / -0.5 4 -0.5 / -0.5 -0.5 -0.5 | 0 |
| Emboss | -2 -1 0 / -1 0 1 / 0 1 2 | 0 |

- Angle turns the tap places around the pixel, so it turns the light of Emboss and the direction of a custom grid. At
  Angle 0 the taps are the taps of today. At other angles the taps fall between texels and read with the linear sampler.
- A kernel with the sum 0 needs Bias 0.5 to center on grey. Bias stays a value: the presets of HighPass, Edge and Emboss
  set it.
- Normalize acts on Custom only: the fixed grids already give the right level.

The card, from top to bottom:

```
Kernel        [Sharpen          v]
Amount | Angle | Radius
Bias   | Mip
> Custom                      (shows when Kernel is Custom)
    Top | Middle | Bottom      (Row0, Row1, Row2)
    Normalize
```

## Names

| Name | Keep, change or add | Reason |
|---|---|---|
| `Kernel` | Add | The word of the shader and of the README for the grid. |
| `ConvolutionKernel` (enum in `CMiX.Core/Shaders`) | Add | The family of the enums of the shader pins: `EdgeMethod`, `SharpenCombine`. |
| `Amount` | Add | The word of Sharpen, Emboss and Metallica for the strength. |
| `Angle` | Add | The word of DropShadow and ShiftRGB for a turn in cycles. |
| `Row0`, `Row1`, `Row2` | Keep | Pin names. The view shows them as Top, Middle and Bottom. |
| `Radius`, `Mip`, `Bias`, `Normalize` | Keep | No change of meaning. |
| `CustomIsExpanded` | Add | The state of the Custom expander, as `BlurIsExpanded` of Shadow. |
| Presets | Change | Convolution keeps its grid as Custom. HighPass, Sharpen3x3 and Emboss use the list. Soften and Edge are new. |

## Phase 1: shader

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 1.1 | 3 | `CMiXConvolution_TextureFX.sdsl`: the pins Kernel, Amount and Angle, the fixed grids, the turn of the taps with `CMiXTurn`, the lerp from the input. A fast path for Amount 0. README row and section. | `ShaderRuleTests` pass. The owner compiles it in vvvv: no red node. |

## Phase 2: Core

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 2.1 | 2 | `ConvolutionKernel` enum with its line in `CMiX.Core/Shaders/README.md`. `Convolution`: Kernel, Amount, Angle, `CustomIsExpanded`, and Bindables in the order of the pins. `ConvolutionModel`: Kernel Sharpen, Amount 1, Angle 0, the grid of today. `ConvolutionPresets`: the six presets. | `FactoryPresetsTests` and `PresetCoverageTests` pass, with a test that each preset gives its kernel. |

## Phase 3: Studio

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 3.1 | 2 | `Convolution.axaml` as the card above. The Custom expander shows with `EnumMatchConverter`. The captions Top, Middle and Bottom go into `Allowed` of `CaptionBindingTests`. | `SizeLiteralTests`, `CaptionBindingTests`, `SectionColorTests` and `ExpanderLookTests` pass. The owner sees the list, and the expander shows only for Custom. |

## Phase 4: patch (owner)

| Step | Work | Done when |
|---|---|---|
| 4.1 | Link Kernel, Amount and Angle on the node. Link the floats again in the new order of `Bindables`. | Sharpen at Amount 0 gives the exact input, and at 1 the full sharpen. Emboss turns its light with Angle. Custom with the grid of today gives the look of today. |
