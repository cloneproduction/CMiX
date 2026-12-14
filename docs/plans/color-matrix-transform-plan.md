# Color Matrix transform plan

## Purpose

During a show at Dataland, the operator inverts, shifts or tints the color of a layer with the ColorMatrix filter, often
with an LFO on one value. Today the card shows Row0 to Row3 and Offset: 20 numbers, and no number says what it does to
the picture. After this plan the card shows one Transform, as a 3D Transform: Translate, Rotation and Scale, in the
space that Space selects. The shader gets one matrix pin in place of five vector pins.

## What changes for the operator

| Today | After |
|---|---|
| Row0.X = -1, Offset.X = 1 inverts red | Scale X = -1 inverts red |
| A hue turn needs 9 numbers of the rows | Rotation X turns the hue in Oklab |
| Row3 and Offset W set the alpha (the black in CMYK) | Scale W and Translate W set it |
| A row can mix two channels: red from green | Lost: a Transform cannot mix channels freely. Only a turn mixes them |

## Design

- The three components of Space get an affine transform: scale, then rotation, then translation, around the centre of
  the space. This is the order of the vvvv node `TransformSRT`.
- The centre is the middle of each component: 0.5 in RGB, HSV, HSL and CMYK, which is middle grey in RGB. In Oklab it
  is L 0.5, a 0, b 0: mid lightness and no color. So Scale makes contrast around the centre, and in Oklab Rotation X
  turns the hue and keeps every grey. The fourth component also has the centre 0.5: Scale W -1 inverts the alpha.
- The fourth component (the alpha, or the black in CMYK) gets a scale and a translation only. A rotation has no meaning
  on one component.
- The patch builds the matrix each frame from the values after modulation, with the vvvv node `TransformSRT`. So every
  value stays modulatable, and CMiX.Core needs no matrix type.
- The shader multiplies as the other shaders of CMiX do, a row vector on the left: `mul(w, World)` in
  `CMiX.Engine/shaders/DrawFX/Instancing_DrawFX.sdsl:14`.
- The patch links each value to its pin by the label, so the order of `Bindables` does not move a pin
  (`docs/plans/value-labels-plan.md`, Purpose).

## Names

| Name | Keep, change or add | Reason |
|---|---|---|
| `ColorMatrix`, `ColorMatrixModel`, `ColorMatrixPresets` | Keep | The filter still multiplies by a matrix. A new name breaks the `$type` of a project, the presets and the patch for no gain |
| `Space`, `Clip` | Keep | No change |
| `Row0`, `Row1`, `Row2`, `Row3`, `Offset` | Remove | The Transform replaces them |
| `MatrixIsExpanded` | Remove | Translate, Rotation and Scale are on the card with no expander. The UV Transform of every filter stays |
| `Translate` (`ModulatableVector4`) | Add | The word of `UVTransform` and `TexCoordModifier` on the card. W is the fourth component |
| `Rotation` (`ModulatableVector3`, in cycles) | Add | The word of `RotationModifier`. Cycles, as vvvv |
| `Scale` (`ModulatableVector4`, default 1, 1, 1, 1) | Add | The word of `ScaleModifier`. W is the fourth component |
| Shader pin `ColorTransform` (`float4x4`) | Add | The matrix of the three components. `Transform` is taken: `CMiXFilterBase.sdsl:8` holds the UV matrix of every filter |
| Shader pins `ScaleW`, `TranslateW` (`ComputeFloat`) | Add | The fourth component |
| Preset `RGB Shift` | Change to `Invert Lightness RGB` | The filter ShiftRGB has almost the same name and does another job: it moves the channels apart on the picture. This preset inverts the grey part of each pixel and keeps its hue |

## Phase 0: wait

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 0.1 | - | The other session commits its open work on the filters. `ColorMatrix.axaml` is in it | `git status` shows no change in `Texturing/Filters` |

## Phase 1: Core and Studio

### Step 1.0, complexity 1 (Sonnet): the name of the preset

Files: `ColorMatrixPresets.cs`, `ApplyPresetTests.cs`, `TransactionManagerTests.cs`, `CMiX.Engine/shaders/TextureFX/README.md`,
`docs/plans/preset-coverage.md`. One commit, before step 1.1.

```csharp
// before
Preset.Named("RGB Shift", new ColorMatrixModel
// after
Preset.Named("Invert Lightness RGB", new ColorMatrixModel
```

Test: `FactoryPresetsTests`, `ApplyPresetTests`, `TransactionManagerTests`. The owner checks in the Studio: the preset
list of a ColorMatrix shows Invert Lightness RGB, and no RGB Shift. Old projects do not matter.

### Step 1.1, complexity 3 (Opus): the values and the presets

Files: `ColorMatrix.cs`, `ColorMatrixModel.cs`, `ColorMatrixPresets.cs`, `FactoryPresetsTests.cs`, `ApplyPresetTests.cs`,
`TransactionManagerTests.cs`.

```csharp
// before
Row0 = parts.Make<ModulatableVector4>().Labeled(nameof(Row0)); // and Row1, Row2, Row3, Offset
// after
Translate = parts.Make<ModulatableVector4>().Labeled(nameof(Translate));
Rotation = parts.Make<ModulatableVector3>().Labeled(nameof(Rotation));
Scale = parts.Make<ModulatableVector4>().Labeled(nameof(Scale));
```

```csharp
// before
Preset.Named("Invert Red", new ColorMatrixModel { Row0 = Row(-1f, 0f, 0f, 0f), Offset = Row(1f, 0f, 0f, 0f), Clip = NoClip() }),
// after
Preset.Named("Invert Red", new ColorMatrixModel { Scale = Vector(-1f, 1f, 1f, 1f), Clip = NoClip() }),
```

`Bindables`: Clip, Translate X Y Z W, Rotation X Y Z, Scale X Y Z W. The 18 presets keep their result.
Invert Lightness RGB is a mirror across the grey axis: Scale -1 on X, Y and Z, and a half turn around the axis (1, 1, 1),
with no Translate. The step computes the three angles of that half turn in the angle order of
`TransformSRT` (Stride `Matrix.RotationYawPitchRoll`), and a test multiplies the matrix of the preset and compares it
with the old rows, to 1e-5. The three tests of `FactoryPresetsTests` that read `Row0`, `Row3` and `Offset` read `Scale`
and `Translate`. Test: `FactoryPresetsTests`, `ApplyPresetTests`, `TransactionManagerTests`, `ModifierTests`.
No change is visible yet: the view still binds the old names, so step 1.2 lands in the same commit.

### Step 1.2, complexity 2 (Opus): the card

File: `Views/Texturing/Filters/ColorMatrix.axaml`. In the same commit as step 1.1.

```xml
<!-- before -->
<ui:ExpanderIndented Header="Matrix" IsExpanded="{Binding MatrixIsExpanded}">
    <Modulation:Vector4Modulatable Caption="{Binding Label}" DataContext="{Binding Row0}" /> <!-- 5 rows -->
<!-- after -->
<ui:ExpanderIndented Header="Transform" IsExpanded="{Binding TransformIsExpanded}">
    <Modulation:Vector4Modulatable Caption="{Binding Label}" DataContext="{Binding Translate}" />
    <Modulation:Vector3Modulatable Caption="{Binding Label}" DataContext="{Binding Rotation}" />
    <Modulation:Vector4Modulatable Caption="{Binding Label}" DataContext="{Binding Scale}" />
```

Test: `CaptionBindingTests`, `SizeLiteralTests`, `PanelFilterTests`. The owner checks in the Studio:

- The card shows Space, Clip, Translate, Rotation and Scale, with no expander. The UV Transform of the filter stays.
- Scale shows 1 on X, Y, Z and W for a new ColorMatrix.
- The preset Invert Red shows Scale X -1 and Translate X 1.
- A modulator on Rotation X moves the value.

## Phase 2: the shader

### Step 2.1, complexity 3 (Opus)

Files: `CMiXColorMatrix_TextureFX.sdsl`, `CMiX.Engine/shaders/TextureFX/README.md` (section ColorMatrix and its table).

```hlsl
// before
compose ComputeFloat4 Row0; // and Row1, Row2, Row3, Offset
c = mul(m, float4(c.xyz, src.a)) + offset;
// after
float4x4 ColorTransform;
compose ComputeFloat ScaleW;
compose ComputeFloat TranslateW;
float4 centre = Space == 4 ? float4(0.5, 0, 0, 0.5) : 0.5; // Oklab
c.xyz = mul(float4(c.xyz - centre.xyz, 1), ColorTransform).xyz + centre.xyz;
c.w = (c.w - centre.w) * ScaleW.Compute() + centre.w + TranslateW.Compute();
```

No test: the engine has no shader test. The owner checks in step 3.1.

## Phase 3: the patch (the owner)

### Step 3.1: the owner patches the ColorMatrix node

- `TransformSRT` takes Translate X Y Z, Rotation X Y Z and Scale X Y Z, and gives the `ColorTransform` pin.
- Scale W goes to `ScaleW`, Translate W to `TranslateW`.

The owner checks in the Studio, with a picture on the layer:

- A new ColorMatrix shows the picture as it is.
- Translate X 1 on a black picture gives red. If it gives no change, the matrix is transposed: the shader uses
  `mul(ColorTransform, ...)`.
- Invert RGB, Invert Hue and Invert Black look as before.
- Invert Lightness RGB: a dark grey becomes a light grey, and a red stays red.
- Space RGB, Scale X Y Z 2: the contrast goes up, and middle grey stays middle grey.
- Space Oklab, Rotation X 0.5: the hue turns half a cycle, and the grey stays grey.
