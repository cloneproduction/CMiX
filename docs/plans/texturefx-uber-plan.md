# TextureFX uber shaders: review and plan

Review of the report of the merges (now section 6), `docs/ui-kit/mockups/uber-*.html`, `uber-data.js` and `uber-code.js`,
checked against VL.Addons on disk (D:\GitHub\VL.Addons, commit a71bdd1 of 2026-03-01), the VL.Stride shaders of
vvvv gamma 7.1-0164 and 7.2-0022 on disk, two spikes in vvvv 8.0-0123, the CMiX engine patch and the CMiX Core.
Review: 2026-11-30. Decisions: 2026-11-30 and 2026-12-01. Nothing is coded in the repository.

Path keys in the evidence columns:

- `R` = the report of the merges. Section 6 holds its facts, corrected by section 1. `R 6.3` names the part of section 6. A finding with `R` names what the report said before the correction. `D` = `docs/ui-kit/mockups/uber-data.js`, `C` = `docs/ui-kit/mockups/uber-code.js`
- `F`, `S`, `M`, `U` = `D:\GitHub\VL.Addons\VL.Addons.Stride\shaders\TextureFX\{Filters, Sources, Mixer, Utils}`, the suffix `_Internal_TextureFX.sdsl` left out
- `VLS` = `C:\Program Files\vvvv\vvvv_gamma_7.1-0164-g42ad9555c3-win-x64\packs\VL.Stride.Runtime\stride\Assets\Effects` (the same files in 7.2-0022)
- `TFX` = `C:\Program Files\vvvv\vvvv_gamma_7.2-0022-g7b889ed43d-win-x64\packs\VL.Stride.TextureFX\shaders`
- `T` = `docs/tiled-rendering.md`, `RM` = `CMiX.Engine/shaders/TextureFX/README.md`

## Summary

The layers, the tiling rule and the pin rule of the preparation are sound. Six things were not ready to code, and the
owner closed every one of them (section 1):

1. The merge table did not pass the merge rule as written: about 45 old shaders differ in a formula or a mode, about
   25 in a quirk. Closed: the uber shader is better, not the same. A quirk is not a result. Every useful old shader exists
   in CMiX, as a better preset, as a neutral pin, or as its own file on the base.
2. The sketch added a `Mix` pin next to the `Control` pin of `FilterBase`. Closed: the base builds on `TextureFX` and
   writes its own `Shading()`. There is no Control. Mix is the one lerp. A source has no Input, no Mix, no Blend Mode.
3. The filter base took the float path to the composition position and turned around the composition origin. Closed:
   the integer path, and a Transform around the composition center with the composition aspect (spike S1).
4. A pin of a shared mixin had one default for every file. Closed by spike S8: a file cannot redeclare an inherited pin
   (vvvv crashes), so a mixin holds functions and each file holds its pins.
5. Three enum strings named types that do not exist or do not fit. Closed: the enums live in the new C# project
   `CMiX.Shaders`; the shader files stay next to the old copies.
6. The vvvv install 8.0-0123 holds no shader sources. Closed: the facts come from the 7.1 and 7.2 sources, the spikes
   ran on 8.0-0123, and the library must also run on the build of the engine.

The scope is the shader library, tested in vvvv. The Core, the Studio and the engine patch are the next project. The
plan has nine phases: decisions and spikes (done), the foundation with the first file Threshold, three waves of uber
files, one wave of own files, documentation, removal. One commit per step, the build and the tests passing at each. The
owner tests every shader by hand in vvvv.

## 1. Decisions

Conclusion: every question of the review is answered. This section is the record; the plan in section 3 follows it.

| Date | Topic | Decision |
|---|---|---|
| 2026-11-30 | A result | The uber shader is better than the old one, not the same: better organized, clearer code, well named, the right color space. A quirk of the old code (a bug, an unclamped value, a truncated compare, a fixed color) is not a result. A preset gives the intended look of the old shader, done right. The README row names what the preset corrects |
| 2026-11-30 | Scope | The shader library, tested in vvvv. No Core model, no Studio card, no engine class, no preset menu. All 35 uber files, in the order of risk. A preset is a row of pin values in the README and in the test patch |
| 2026-12-01 | Mix | The base declares Mix and drops Control. It inherits `TextureFX`, not `FilterBase`, and writes its own `Shading()`, as the CMiX sources do (`Noise_CMiX_TextureFX.sdsl:21`). Spike S1 confirmed it |
| 2026-12-01 | Sources | A generator generates, nothing else. No Input, no Mix, no Blend Mode. `CMiXSourceBase : TextureFX, TileParams, ScreenTile` holds Transform (it moves the pattern in composition space) and `abstract float4 Core(float2 cuv)`. A pattern over a picture is a Blend node after the source. The line "a generator has an Input too" of the report (`R 6.3`) was a mistake |
| 2026-12-01 | The home | The enums live in a new C# project `CMiX.Engine/csharp/CMiX.Shaders/src/CMiX.Shaders.csproj` (`[assembly: ImportAsIs(Namespace = "CMiX.Shaders", Category = "CMiX.Shaders")]`, output to `lib/net10.0`, net10.0 because VL.Core 2026.8 supports net10.0 only). A vvvv document references it as a project dependency, as the engine does with `CMiX_ENGINEUtils`. The shader files live in `CMiX.Engine/shaders/TextureFX`, next to the old `_CMiX` copies, with the prefix `CMiX`: the bases and the mixins in `Common`, the uber files in `Filters`, `Sources` and `Mixer`. The owner chose this on 2026-12-01 after a first try as a vvvv package with its own `shaders` folder: the engine document finds this folder on its own, and no package repository or package `.vl` is needed |
| 2026-12-01 | The enums | In `CMiX.Shaders/src`, one type per file: `Read` (17 values: Luma, Red, Green, Blue, Alpha, Hue, Saturation, Value, Lightness, Cyan, Magenta, Yellow, Black, OklabL, Max, Average, Length), `AlphaBlend` (8), `SampleMode` (NearestNeighbor, Linear, CubicBSpline, CubicCatmullRom, the order of `ResizeInterpolationType`, default Linear), `Orientation` (2), `TextureSpace` (Tile, Composition), `BlendMode` (the 41 names of `CMiX.Core.Texturing.BlendMode`, in the same order). A pin binds `[EnumType("CMiX.Shaders.Read, CMiX.Shaders")]`. Core keeps its own `BlendMode` until the next project moves it. Added 2026-12-02 (step 4.6): `ColorSpace` (RGB, HSV, HSL, CMYK, Oklab, the list of the mockups) for ConvertColor (From, To), ColorMatrix and a later Quantize pin; the conversions live in `CMiXColorSpaceMath` |
| 2026-12-01 | The Blend stage | Set by recommendation, the owner had no preference. The modes that are light math (Normal, Average, Darken, Multiply, Lighten, Screen, Add, Difference, Subtract, Divide, the burns and dodges) run on linear values. The modes with a pivot at mid grey (Overlay, Soft Light, Hard Light, Pin Light, Vivid Light, Linear Light, Hard Mix, Reflect, Glow, Freeze, Heat, Phoenix, Negation, Exclusion, Grain Extract, Grain Merge) and the component modes (Hue, Saturation, Color, Lightness, Value) encode before and decode after, in one uniform branch on the mode. So 0.5 is the middle the user expects. A comment in the blend shader lists each kind |
| 2026-12-01 | Color space | A pin whose value the user reads as a level (Threshold 0.5 is mid grey, Levels, Contrast around a pivot, a gradient position) works on encoded values, as rule 2 of the report says. A pin that is an amount of light (Exposure, a blur weight) works on linear values |
| 2026-12-01 | Alpha From | A texture input like Input, with one enum pin `Alpha From Space`. Tile: a part of the composition, read at the same place as Input. Composition: a whole picture, read at the composition position, so a logo shows once over the wall. On one machine both give the same picture. The enum changes how the pin reads, never whether it works |
| 2026-12-01 | The vvvv build | The spikes and the tests run on 8.0-0123, the install on disk. The library must also work on the build of the engine (VL.Core 2026.8.0-0296). Each wave step compiles on both before the owner accepts it. A doubt on an 8.0 fact is settled by a compile on 8.0-0123 or by the VL.StandardLibs sources on GitHub at the 2026.8 tag |
| 2026-12-01 | Names | Lens (Twirl, Magnify, PolarToCartesian), Wave (Wave_Warp, DistortSin), Motion (the path blurs), Spread, and the mixers Blend, Wipe, WipeRadial (Ripple, BandedSwirl), WipeChromatic (FlyEye), WipeDrip (DropFade, Leaking). The mixins carry the CMiX prefix: `CMiXValueRead`, `CMiXBandSelect`, `CMiXGradientLookup`, `CMiXColorSpaceMath`, `CMiXShapeDistance`, `CMiXLatticeCells`, `CMiXKernelReduce`, `CMiXNoiseHash`, `CMiXPolarCoords`, `CMiXFaderTwoInputs`. The package keeps its own `CMiXBlendOperations` |
| 2026-12-01 | Gamma | One Gamma, as in DaVinci Resolve. Lift, Gamma and Gain are three color wheels, grey is neutral; a grey is the master dial of Resolve. The scalar Gamma pin of the sketch goes; the Levels preset sets a grey Gamma. The pin keeps the name Gamma |
| 2026-12-01 | Invert | A number from 0 to 1 on every file: `m = lerp(m, 1 - m, Invert)` |
| 2026-12-01 | The lost formulas | Every useful old shader exists in CMiX. "Keeps its own file" means a file in the package on the same base (Transform, Mix, Blend, the tiling), not a VL.Addons node. Each open row of the merge table (section 2.3) goes one of three ways: a better preset when the intent is the same; a pin on the uber file when it is math only, neutral at its default and costs the other presets nothing; its own file when the formula is another intent or needs another read. The 50 files of "Keep their own file" in the report also move onto the base, as wave 4. The 45 multi pass and one of a kind files stay outside |
| 2026-12-01 | The alpha of the result | The Blend stage composites the colors only. The alpha of the result is the alpha of the core, mixed by the alpha of Mix: `lerp(col, float4(b.rgb, fx.a), Mix)`. With source over, the alpha could never go below the alpha of the input, so no key could cut a hole (found in step 3.6). A color core returns `src.a`, so its alpha stays. A key returns its matte in alpha. The Keying_Channel preset of Threshold uses a gradient from transparent white to opaque white, with Mix (0, 0, 0, 1). Added 2026-12-02 (step 4.2): the core color enters the Blend at full coverage, `Blend(col, float4(fx.rgb, 1), ...)`, so the alpha of the core does not mix the input color back in; else Premultiply and UnPremultiply could not be exact |
| 2026-12-01 | The process | Phase 2 ended after the spikes S1 and S8. The other spike questions are settled on the real package and the real Threshold file (step 3.6) |
| 2026-12-08 | The mixers | The 16 mixers other than Blend are removed, with the mixin `CMiXWipeSweep`: the owner does not need them. `CMiXBlend` is the one mixer, on `CMiXMixerBase` |

### 1.1 Spike results

| Spike | Result (vvvv 8.0-0123, 2026-12-01) |
|---|---|
| S1 | A base on `TextureFX` with its own `Shading()` compiles, has an `Input` pin, no `Control` pin, and the Filter category. A source on `TextureFX, TileParams, ScreenTile` with a mixin listed after the base renders the sub rectangle. `abstract Core` with a plain child method compiles; `override` on it is a compile error, E0213 "There is no need for the override keyword when overriding the method declaration". A method that returns a `struct` compiles. `AddonColorUtility.LinearToSRgbPrecise` works. A `SamplerState` declared in the shader is a visible pin on the node ("Linear Clamp"), not a hidden one. A `float4x4` pin is all zeros by default; the initializer `float4x4 Transform = float4x4(1, 0, 0, 0, ...)` sets the identity. At the full tile, `CompositionResolution` must equal the texture size, else the filter reads a corner |
| S8 | A child that declares an inherited pin again crashes the node builder (`EffectShaderNodes.GetParameters`, NullReferenceException). A file cannot change the default of an inherited pin. So a mixin holds functions with arguments and no pin; each file declares its own pins with its own defaults |
| S3, partial | A `Texture2D` that a filter declares shows as `Input 2` on the node, by position, not by its declared name. The value of an unconnected texture pin and `[DontConvertToLinearOnRead("Name")]` are settled in step 3.6 |
| S2, S4, S5, S6, S7, S9 | Not run as spikes. Settled in step 3.6: the enum pins show names, a restart after an enum change or not, Mix fed by a texture sampler, the four sample modes, the GPU timing method and its noise, the cost of the strip read, the package layout |

### 1.2 What the report and the pages no longer say

The report and the pages are not changed by this review. These parts of them are superseded by section 1.

| Where | What it says | What holds now |
|---|---|---|
| `R 6.3`, `C:41-47` | a generator has an Input, Mix and Blend | a source generates only |
| `R 6.3`, `C:11-12, 35` | a `Mix` pin next to the `Control` of `FilterBase` | the base is on `TextureFX`; Mix is the one lerp |
| `R 6.6`, `C:76-320` | the pins of a mixin show on the node | a mixin holds functions; each file holds its pins |
| `C:8-9`, `D:22` | `VL.Stride.Shaders.ShaderFX.SampleMode` with four values | the package enum `SampleMode` |
| `C:10-11`, `R 6.5` | `VL.Stride.Effects.Common.BlendMode` | the package enum `BlendMode` |
| `R 6.7`, `D:61-92` | Warp_Radial, Warp_Wave, Blur_Path, Mixer_* without a name | Lens, Wave, Motion, WipeRadial, WipeChromatic, WipeDrip |
| `R 6.8` | the files in `CMiX.Engine/shaders/TextureFX` | still true; the enums are in `CMiX.Engine/csharp/CMiX.Shaders` |
| `R 6.2` | 50 old shaders keep their VL.Addons file | they move onto the base, wave 4 |
| `C:321`, `R 6.7` | Gamma and Gamma Color | one Gamma wheel |
| `C:237, 261` | Invert as a bool | a number |
| `C:259`, `R 6.1` | Alpha From binds white, or a missing texture reads 0 | an `Alpha From Space` pin; the unconnected value is settled in step 3.6 |
| `R 6.5`, `C:243` | `override float4 Core` | `float4 Core`, no keyword (S1) |
| `uber-range.html` Keying_Channel | an opaque strip, the red written into the alpha | a strip with the key in its alpha, Mix (0, 0, 0, 1) |
| `C:146, 224, 309` | `LinearSampler` and `LinearClampSampler` | a `LinearClamp` sampler declared in the base, a visible pin (S1) |

## 2. Review findings

The findings of 2026-11-30, in closed form: each one names the decision or the step that closes it.

### 2.1 Consistency

Conclusion: the four sources tell one story in the big lines. Twelve details differ. None blocks the plan.

| Finding | Evidence | Severity | Closed by |
|---|---|---|---|
| The Read list has 10 values in two places and 14 in three places | `R 6.1` and `uber-range.html:37` list 10; `R 6.5`, `D:14`, `C:84` list 14 | minor | 17 values in the package enum (section 1) |
| The example of the rule still has `Inside, Outside` color pins | `R 6.1`; the Gradient decision replaced them (`R 6.3`) | minor | superseded, section 1.2 |
| The common stage code works in tile UV with a `float3x3` and `SampleWithMode`; the sketch in composition UV with a `float4x4` | `R 6.3` against `C:7, 31-33` | minor | the base of step 3.4 |
| The index page lists "Tile sketches still use ViewSize" as open; the report says the move to composition space is done | `uber-index.html` OPEN "Tile sketches"; `R 6.8` | minor | the base of step 3.4 |
| `Core` has no `override` in the report and `override` in the sketch | `R 6.6` against `C:243`; `FilterBase.sdsl:7` | minor | S1: no keyword |
| GradientMap calls `LookupGradient(t, soft)` in the report and `LookupGradientSoft` in the sketch | `R 6.6` against `C:110` | minor | step 4.1 |
| The counts 126, 50, 91 do not add up by file. Section 2 of the report names 135 entries: 130 VL.Addons files, Halftone twice, Lerp and Premultiply (not VL.Addons files), Voronoi as a condition. VL.Addons has 221 node files and 46 helper and non TextureFX files | `R 6.2`, `R 6.2`; `find` on the VL.Addons shaders (267 files, 236 under TextureFX, 221 `_TextureFX`) | minor | the README of phase 8 counts node files |
| The list of 16 tile aware copies names Checkerboard, which is an own file, and omits Invert_CMiX, which merges into ColorGrading | `R 6.8` against `R 6.2`; `RM` rows Checkerboard and Invert | minor | phase 9 lists the copies |
| The family is "Cell" in the data and "Mosaic family" in the report | `D:52`, `R 6.2`, `uber-cell.html:7` | minor | one word: Mosaic |
| `Lerp` is not a file of VL.Addons and was not found in VL.Stride.TextureFX | `R 6.2`; `find` on both trees | minor | the Blend row of step 6.12 has Blend only |
| The color functions live in `AddonColorUtility` in the report and in VL.Stride `ColorUtility` in the sketch. `LinearToSRgbPrecise` is in `AddonColorUtility` and in VL.Stride `ColorUtilityTemp`, as `float4` functions | `R 6.9` against `C:73`; `AddonColorUtility.sdsl:40, 52`; `VLS/Common/ColorUtilityTemp.sdsl:40, 52` | changes a sketch | `CMiXColorSpaceMath : AddonColorUtility`, with `.rgb` wrappers (S1 used it) |
| The new pin "Checker" is named in the brief but no sketch, data row or decision has it | brief section 7; `R 6.2` | minor | dropped |

### 2.2 The pin rule

Conclusion: two pins of the sketches were dead. The rest follow the rule, with the inert cases of the allowed table.

| Finding | Evidence | Severity | Closed by |
|---|---|---|---|
| `LatticeCells.GridRotation` is declared and never used in `Cell()`. A dead pin on Mosaic, Glyph, Voronoi and Grid | `C:184, 189-206` | changes a sketch | the mixin turns `ctex` before the search and `Local` after it (code below), step 3.3 |
| `ShapeDistance.Sides` is rounded: 3.4 gives 3. The pin works at whole numbers only | `C:170` | minor | the README row says so; a smooth polygon between two side counts is not one formula |
| `SetAlpha.Premultiply` at 0 (straight) zeroes the color where alpha is 0: `w = a > 0 ? pow(a, P) : 0` | `C:290`; `U/SetAlpha:40-44` | minor | `w = pow(max(a, 1e-6), P)`, step 4.2 |
| `ColorGrading.Gamma` divides by zero at 0, and a black Gamma wheel too | `C:321, 325` | minor | `max(gamma, 1e-3)`, step 4.4 |
| `Invert` is a `bool` on Threshold and SetAlpha and a float on ColorGrading | `C:237, 261, 318` | minor | a number everywhere (section 1) |
| `SampleMode` works also without Transform: Mosaic and every warp read through `SampleComposition` | `C:26-28`; the allowed table says Transform identity only (`R 6.1`) | minor | the README row |
| The Read list lacks Max (Dots, ASCII), Average (SetAlpha mode 12) and Length (Colorize) | `F/Dots:35`, `F/ASCII:26`, `U/SetAlpha:37`, `F/Colorize:24` | minor | 17 values (section 1) |
| `ValueRead` computes HSV, the CMYK terms and the max and min before the switch, for every Read value | `C:88-91` | minor | keep; the timing of step 3.6 shows the cost |

```hlsl
// Before (C:189-206): GridRotation is never read.
LatticeHit Cell(float2 ctex)
{
    float s = Size.Compute(), rh = s * RowHeight.Compute(), best = 1e9;

// After: the grid turns around the composition center. The local vector turns back, so the shape keeps its own Rotation.
LatticeHit Cell(float2 ctex, float size, float stagger, float rowHeight, float gridRotation)
{
    float a = gridRotation * 6.2831853;
    float2 g = float2(ctex.x * cos(a) + ctex.y * sin(a), -ctex.x * sin(a) + ctex.y * cos(a));
    // ... the search on g instead of ctex ...
    hit.Local = float2(hit.Local.x * cos(a) - hit.Local.y * sin(a), hit.Local.x * sin(a) + hit.Local.y * cos(a));
```

### 2.3 The merge rule

Conclusion: read as written, the merge rule held for 48 of the 130 old files, held with one more pin for 19, needed a
timing for 12, and failed for 51. The failures were of two kinds: a quirk (about 20 files) or a lost formula or mode
(about 31 files). The decision "a result" and the decision "the lost formulas" of section 1 close every row. The last
column of the table says how.

"Reads" counts the texture reads per pixel of the old shader, with the one read that `FilterBase` makes for every filter
(`VLS/TextureFX/Filters/FilterBase.sdsl:11`) and the two that `MixerBase` makes for every mixer (`MixerBase.sdsl:10-11`).
Whether the compiler drops an unused read is measured in step 3.6.

| Uber | Old shader | Reads old | What differs | Cost old to new | Decision |
|---|---|---|---|---|---|
| Threshold | Threshold | 1 | reads the red channel only (`ThresholdOperations:21`): a Read Red preset. The ramp is linear and centered on the threshold with `fwidth` antialiasing (`:25`); the band is a one sided smoothstep | 1 to 2 (the gradient strip) | a better preset |
| Threshold | Pulse | 1 | no time term; a linear notch that is negative inside the plateau and 0 outside also when inverted (`PulseOperations:37-44`) | 1 to 2 | a better preset |
| Threshold | Shadows, Midtones, Highlights | 1 | the output is the source color times a pow 4 luma weight through `SmoothLerp`, alpha 1 (`ColorGradingOperations:68-92, 181-186`). A mask preset with Multiply is close, the curve differs | 1 to 2 | a better preset |
| Threshold | Keying_Luma | 1 | a linear ramp (`AddonKeyingBase:10-19`), Rec.601 luma (`AddonShaderUtils:49`), R32 output | 1 to 2 | a better preset |
| Threshold | Keying_Channel | 2 (+1 mip) | the key is read at a mip level (`AlphaBlur`, `F/Keying_Channel:27`); the source RGB passes through with the new alpha; sqrt premultiply (`:44`) | 3 to 2 | the pin Blur, a mip level on the read |
| GradientMap | GradientMap | 1 | HDR luma above 1 extrapolates today (`F/GradientMap:15-17`); the output alpha is the gradient alpha times the source alpha | 1 to 2 | a preset; keep `g.a * src.a`; the strip cost is measured in step 3.6 |
| GradientMap | Wave_Display | 2 | nothing (`F/Wave_Display:16-17`) | 2 to 2 | a preset |
| GradientMap | TriColor | 1 | `SingleChannel` false maps each channel on its own (`F/TriColor:40-43`); `ClampColor` false extrapolates | 1 to 2 | a better preset, single channel |
| GradientMap | Colorize | 2 | reads `length(rgb)` (`F/Colorize:24, 40`), alpha 1 | 2 to 2 | a preset with Read Length |
| GradientMap | MapColor | 2 to 5 | five 2D lookups and an RGBA mode (`F/MapColor:100-111`) | 2 to 2 | the 1D modes as presets; the 2D lookups as its own file |
| GradientMap | Colorama | 1 + buffer loop | nothing when the node bakes the colors into the strip (`F/Colorama:29-35`) | faster | a preset |
| SetAlpha | SetAlpha | 1 | needs Read Average and an Opacity on the alpha (`U/SetAlpha:25-44`); the default is inverted today | 1 to 2 (Alpha From) | a preset, with Read Average and an Opacity pin |
| SetAlpha | UnPremultiply | 1 | the guard for a = 0 | 1 to 2 | a preset |
| Keying | Keying_Chroma | 1 | the YUV distance holds at Luma Weight 0; the ramp is linear; the alpha shifts the YUV offset (`AddonShaderUtils:240-246`) | 1 to 1 | a preset |
| Keying | ThresholdDiscard | 2 | replaces the key with `Texture1`, an RGBA distance, a hard edge (`F/ThresholdDiscard:10-11`) | | its own file, a mixer |
| ColorGrading | ColorGrading | 1 | the 19 `AdjustmentWeight` masks weight the strength per pixel (`F/ColorGrading:25-46`); the operations change alpha | 1 to 1 | a preset; the weight is a Threshold file into Mix |
| ColorGrading | HSCB | 1 | HueCycles, a saturation gamma, a power contrast on the vector length (`F/HSCB:35-40`) | 1 to 1 | a better preset |
| ColorGrading | Vibrance | 1 | a factor per channel (`VibranceOperations:18`) | 1 to 1 | a preset; Vibrance is a color |
| ColorGrading | Levels | 1 | per channel levels including alpha, the exponent is Gamma not 1/Gamma, a clamp mode between gamma and output (`F/Levels:61-75`) | 1 to 1 | a preset, with the Clamp pin |
| ColorGrading | Bias | 1 | the Schlick curve `x / ((1/c - 2)(1 - x) + 1)` (`F/Bias:14-17`); a gamma is another curve | 1 to 1 | a better preset |
| ColorGrading | Clamp | 1 | `clamp(c, Min, Max)` per channel with alpha (`U/Clamp:15`); OutLow and OutHigh remap, they do not clamp | 1 to 1 | a preset; a Clamp pin at the end of the chain |
| ColorMatrix | Invert | 1 | 16 modes (`InvertOperations:10-25`); the Invert number inverts RGB only | 1 to 1 | a preset of ColorMatrix per mode |
| Quantize | Posterize | 1 | a soft step `Smooth` between levels, float4 Levels and Phase (`F/Posterize:30`) | 1 to 1 | the pin Softness |
| Quantize | Quantize | 1 | nothing, with float4 StepSize and an alpha switch (`F/Quantize:26-29`) | 1 to 1 | a preset |
| Quantize | Dither | 1 | an 8 by 8 Bayer table and a PS1 5 bit mode (`F/Dither:13-96`) | 1 to 1 | a preset, the table copied |
| Quantize | NoiseDithering | 2 | its own hash and a grain exponent (`F/NoiseDithering:18-54`) | 2 to 1 | a better preset |
| ColorMatrix | ColorMatrix, TransformColor | 1 | ColorMatrix saturates, TransformColor does not (`ColorMatrixOperations:8`, `F/TransformColor:10`) | 1 to 1 | presets |
| ConvertColor | ConvertColor | 1 | nothing (`F/ConvertColor:45-48`) | 1 to 1 | a preset |
| ConvertColor | ConvertColorSpace | 1 | the Gamma pin works in two of six modes (`U/ConvertColorSpace:18-23`), a 16 bit float output | 1 to 1 | its own file |
| ToneMapping, ToneMappingChannel | the six ToneMapping files | 2 | all six read `Texture1` for the average luminance (`ToneMappingOperations:89-92`): auto exposure, KeyValue, AutoExpReact, BloomThreshold. A global statistic (G7), not tile able | 2 to 1 | the pin Average Luminance, a value the patch supplies, 1 by default |
| Mosaic | Tiles | 2 | nothing (`F/Tiles:12-13`) | 2 to 2 | a preset |
| Mosaic | Dots | 2 | Read Max, the color normalized to max 1, fwidth antialiasing (`F/Dots:35-43`) | 2 to 2 | a preset, with Read Max |
| Mosaic | Halftone 0, 1, 4 | 2 | mode 4 is a bar from the left edge (`F/Halftone:96-104`) | 2 to 2 | presets |
| Mosaic | Halftone 2 | 2 | an unclamped soft ramp (`:54-64`) | 2 to 2 | a better preset |
| Mosaic | Halftone 3 | 4 | three neighbour dots add up (`:78-89`) | 4 to 2 | a better preset |
| Mosaic | LumaDots | 2 | four fixed luma steps that swap dot and background (`F/LumaDots:42-69`) | 2 to 2 | a better preset |
| Mosaic | ThermalPrinter | 2 | a six step width table, left anchor, fixed colors (`F/ThermalPrinter:36-57`) | 2 to 2 | a better preset |
| Mosaic | CrossStitch | 2 | pixel exact one texel diagonals (`F/CrossStitch:36-47`) | 2 to 2 | a better preset |
| Mosaic | Crochet | 2 | random per cell offsets, alternate rotation, stripe noise, hue jitter (`F/Crochet:42-72`) | 2 to 2 | the pin Jitter, from the noise hash |
| Mosaic | Hexagonize | 5 | a luma weighted partial pixelation that needs a dependent read (`F/Hexagonize:27-34`) | 5 to 2 | a better preset, Pixelate 1 |
| Mosaic | OldGlass | 2 | a partial lerp of the sample position to the cell corner (`F/OldGlass:31-35`) | 2 to 2 | a preset; Pixelate lerps the position (`C:339`) |
| Mosaic | Mosaic | 2 | Stripes is lost (`F/Mosaic:26`) | 2 to 2 | a preset, minus Stripes |
| Mosaic | Hatch_Line, Hatch_Dot | 2 | Read Max of sqrt(rgb) and the blue channel, a slope 1:5 (`F/Hatch_Line:40-45`, `F/Hatch_Dot:24-29`) | 2 to 2 | presets, with Read Max |
| Mosaic | Hatch_Square, Hatch_Cross | 1 | per axis widths from R and G; pixel exact diagonals in three tiers (`F/Hatch_Square:27-29`, `F/Hatch_Cross:25-64`) | 1 to 2 | better presets |
| Glyph | ASCII | 3 | a pow 5 response, the max channel, a half resolution grid, the color normalized (`F/ASCII:19-36`) | 3 to 3 | the pin Response |
| Glyph | Halftone 5 | 3 | nothing, with Glyph Count 1 and a gain (`F/Halftone:110-115`) | 3 to 3 | a preset |
| Transform | Transform, TransformSRT, Translate, Rotate, Scale | 1, 4 or 9 | nothing (`F/Transform:17`, `F/TransformSRT:25-30`) | same | presets |
| Transform | AddonCrop | 1 to 9 | needs a Point mode (`U/AddonCrop:16-22`) | same | a preset; `SampleMode` has NearestNeighbor |
| Lens | Twirl, Magnify, PolarToCartesian | 1 | Twirl and PolarToCartesian use Mirror and Repeat samplers (`F/Twirl:16`, `F/PolarToCartesian:45`), not allowed on a tile | 1 to 1 | presets, Clamp |
| Lens | Muffy | 1 | per axis sine rings, not radial (`F/Muffy:29`) | 1 to 1 | its own file |
| Displace | Displace, Displace_Normal, Displace_Height, DistortFlow | 2 to 5 | the normal and the height map are `compose ComputeFloat4` pins today (`F/Displace_Normal:9`) | same | presets |
| Displace | DisplaceWarp | 2 | a diagonal only offset from `sin(scalar)` (`F/DisplaceWarp:43`) | 2 to 2 | a better preset |
| Displace | DisplaceChannel | 3 to 6 | the 15 channel modes are the Read list (`F/DisplaceChannel:25-39`) | 3 to 2 | presets with Read |
| Displace | ShiftRGB | 3 | three reads, one per channel, with a hue turn before and after (`F/ShiftRGB:27-40`). A per channel amount makes every Displace preset read three times | 3 to 3 | its own file |
| Displace | Anaglyph | 3 | the depth is the input at a mip, R and GB split (`F/Anaglyph:24-31`) | 3 to 2 | its own file |
| Wave | Wave_Warp | 1 | five shapes with two period rules, a noise row band (`F/Wave_Warp:30-64`) | 1 to 1 | presets; Sharpness and Skew give the five shapes |
| Wave | DistortSin | 1 | an octave chain with a scale per iteration (`F/DistortSin:44-45`) | 1 to 1 | a preset, with the pin Octave Scale |
| Blur | AddonBlur 1, 2, 3, BlurNoMips, BlurMips | 9, 9, 9, 9, 1 | nothing; the three pass chain is patch work in VL.Addons (`VL.Addons.Stride.vl:35691-35729`), as `BlurPass1_CMiX` to `BlurPass3_CMiX` | same | presets |
| Blur | BlurMax 0, 1, 2 | 9 | a per channel max of 9 taps at a mip (`F/BlurMax_Pass0:13-29`) | 9 to 9 | presets; Reduce with an exact max (code below) |
| Blur | Dilate, Erode | 9 to 16641 | pick the whole pixel with the max or min luma, then a threshold lerp (`F/Dilate:50-59`) | same | the pin Reduce By (Channel or Pixel) |
| Motion | BlurDirectional, BlurRadialPass, BlurFlow | 16 | nothing (`BlurDirectionalBase:26-33`, `F/BlurRadialPass:29-32`, `F/BlurFlow_Pass0:33-43`) | same | presets |
| Motion | Blur_Radial_3D | 32 | the center is a 3D point projected by the camera (`F/Blur_Radial_3D:17-26`) | same | a preset; the patch projects the point |
| Motion | Glow_Radial | 1 | the loop runs once: `for (...);` (`F/Glow_Radial:39`) | 1 to 32 | a preset with the intended 32 taps |
| Motion | BarrelBlurChroma | 12 | a spectral weight per channel and tap (`F/BarrelBlurChroma:36-60`) | same | its own file |
| Motion | Blur_Noise | n | a tint, a ddx ddy emboss, a vignette (`F/Blur_Noise:59-73`) | same | its own file |
| Spread | the three Spread files | Count | each tap is blended with a BlendMode, not averaged (`F/CircleSpreadSampling:59`); Random has a Seed | same | presets, with the pins Tap Blend and Seed |
| Edge | Edge | 1 to 12 | nothing (`F/Edge:40-71`) | same | presets |
| Edge | Charcoal | 3 | its own formula, not the Edge type 3 (`F/Charcoal:39-42` against `F/Edge:81-86`) | 3 to 3 | a preset, as a fifth Method value |
| Convolution | Convolution | 8 | the kernel is fixed today (`F/Convolution:27-29`) | same | a preset; the file gets a Kernel pin |
| Convolution | HighPass | 9 | the Overlay step is the common Blend stage; `offset[8]` uses `step.x` for y (`F/HighPass:45, 64-69`) | same | a better preset |
| Sharpen | Sharpen, UnsharpMask | 3, 15 | Sharpen multiplies (`F/Sharpen:43`), UnsharpMask adds over 7 mip levels with a Shape (`F/UnsharpMask:41-53`) | | presets; the file is UnsharpMask with the pins Combine (Add, Multiply), Shape and Level Count |
| NormalMap | NormalMap, NormalGlow | 5, up to 53 | NormalGlow has a Shape (`F/NormalGlow:34-53`) | same | presets, with a Shape pin |
| Kuwahara | Kuwahara | 4 K squared | four square boxes, not sectors (`F/Kuwahara:26-36`) | | its own file |
| Kuwahara | Papari, PolynomalWeighting | 8 R 5 | a Gaussian and a polynomial weight (`F/Kuwahara_Papari:25-44`, `F/Kuwahara_PolynomalWeighting:24-46`) | same | presets, with a Weight enum |
| Noise | Noise, Grain_Source | 0 | nothing (`S/Noise:35-42`, `F/Grain_Source:22-29`) | | presets |
| Fbm | Lava, BubbleNoise | 0 | Lava changes its noise core by Phi (`S/Lava:38`); BubbleNoise averages 5 taps one texel apart (`S/BubbleNoise:145-154`) | | their own files; Fbm is a new file |
| Voronoi | Voronoi_Border, Voronoi_Dots | 0 | nothing (`S/Voronoi_Border:99`, `S/Voronoi_Dots:96-100`) | | presets |
| Voronoi | Voronoi_Inside | 0 | an oscillation `sin(Inside * c.x)` (`S/Voronoi_Inside:97`) | | the pins Inside and Inside Fade |
| Grid | Square, Hex | 0 | nothing (`S/Square:21-27`, `S/Hex:43-44`) | | presets |
| Gradient | Gradient, AddonHalo, AddonHalo_Gradient | 0, 0, 1 | Gradient has a spectral lerp (`S/Gradient:28-37`), the node bakes it into the strip | same | presets |
| Rectangle | Rectangle_Glow | 0 | nothing (`S/Rectangle_Glow:40-41`) | | a preset |
| Rectangle | Pillow | 0 | a product of two one axis smoothsteps with a gamma per axis (`S/Pillow:30-31`) | | its own file |
| Blend | Blend | 2 | nothing (`M/Blend`) | | a preset |
| Wipe | Blind, Circle_Reveal, Dissolve | 2 to 3 | Dissolve takes any `ComputeFloat` as its noise (`M/Dissolve:20`) | same | presets, with a mask compose pin |
| WipeRadial | Ripple, BandedSwirl | 4 | nothing (`M/Ripple:29-43`, `M/BandedSwirl:35-36`) | same | presets |
| WipeChromatic | FlyEye | 6 | nothing (`M/FlyEye:30-36`) | | a preset |
| WipeChromatic | Wave_Scrawler | 6 | a butterfly function (`M/Wave_Scrawler:18-29`) | | its own file |
| WipeDrip | DropFade, Leaking | 5 | DropFade reads its noise from `Texture1` and cuts the border (`M/DropFade:15-41`) | same | presets |

The Reduce pin of Blur: a power mean is not the max. One tap at 1 among 16 at 0 gives 0.957 at p = 64, and `pow` per tap
and channel is not small math (`C:220-228`). Three accumulators give the exact ends with no `pow`:

```hlsl
// Before (C:222-228)
sum += pow(max(t.SampleLevel(LinearSampler, at, 0), 1e-5), p);
...
return pow(sum / Samples, 1 / p);

// After: exact at -1, 0 and 1, one read per tap, no pow.
float4 c = t.SampleLevel(LinearClamp, at, 0);
sum += c; lo = min(lo, c); hi = max(hi, c);
...
float4 mean = sum / Samples;
return r >= 0 ? lerp(mean, hi, r) : lerp(mean, lo, -r);
```

### 2.4 Tiling

Conclusion: the layer design is tile aware. The filter base broke the integer path and the Transform had no center. Both
are closed in the base of step 3.4, as spike S1 built it. The categories and the pad reaches are in phase 6.

| Finding | Evidence | Severity | Closed by |
|---|---|---|---|
| `CMiXFilterBase.CompositionUV` takes the float path `TileToCompositionUV(TexCoord)`. The rule starts from the integer texel. `Tiles_CMiX` takes the integer path | `C:19`, `C:330` against `T` 3.4.4 G4 and `Tiles_CMiX_TextureFX.sdsl:13` | changes a sketch | `CompositionUV` returns `(float2(CompositionTexelIndex(TexCoord, ViewSize)) + 0.5) / CompositionResolution` (code below), S1 |
| The Transform turns around the composition origin with no aspect. The old Transform turns around 0.5 and the CMiX ShaderFX corrects the aspect | `C:31` against `F/Transform:17`, `CMiX.Engine/shaders/ShaderFX/TransformTexture_ShaderFX.sdsl:17` | changes a sketch | the base centers at 0.5 with the aspect from `CompositionResolution` (code below), S1 |
| The grid of `LatticeCells` starts at the composition origin; `Tiles_CMiX` centers its grid on the composition center | `C:196-201` against `Tiles_CMiX_TextureFX.sdsl:17-18` | minor | the grid is centered on the composition center, step 3.3 |
| `KernelReduce` and `FaderTwoInputs` sample with `LinearSampler`, whose address mode is not settled; `GradientLookup` with `LinearClampSampler`, which has no use in VL.Stride or VL.Addons | `C:146, 224, 309`; grep over `TFX` and VL.Addons: LinearSampler 387 uses, LinearClampSampler 0 | changes a sketch | a `LinearClamp` sampler declared in the base, a visible pin (S1); every tile read uses it |
| `CMiXSourceBase` lists `ScreenTile` last, but a file lists its mixins after the base | `C:43`; `RM` Shared mixins; `T` section 6 | changes a sketch when it fails | S1: it works |
| A static texture (a logo on Alpha From) read at tile UV shows once per tile | `C:285`; `uber-alpha.html` presets `Logo`; `T` 3.4.4 G8 | changes a sketch | the pin `Alpha From Space` (section 1) |
| The reach of a Transform on a filter: a move is bounded, a rotation or a scale is not. CatmullRom reads 9 texels, so it adds one texel of reach | `T` section 5, TransformTexture; `VLS/Common/TextureUtils.sdsl:201-211` | minor | the README row of every filter: reach `|translation| * R`, rotation and scale single machine, plus 1 texel for BSpline and CatmullRom |
| Blur, Edge, Sharpen, NormalMap and the old blurs sample mip levels. The sketch of KernelReduce has no mip. The LOD must come from `CompositionResolution` and the mip alignment test applies | `C:224`; `RM` rows BlurPassBase and Edge; `T` 3.4.4 G3 Mip | minor | a `Mip` pin on the kernel files; the README row lists the mip footprint |
| Mosaic Repeat reads the composition center from every cell. Twirl, Magnify, PolarToCartesian and the zoom and spin of Motion read across the composition | `C:337`, `R 6.8`; `T` 3.4.4 G5 unbounded | minor | README rows: "single machine" on those pins, as decided |
| `NoiseHash.ValueNoise` floors a float composition position. With the integer path, both machines floor the same bits. In a source, a cell edge pixel can differ: the documented limit | `C:302-310`; `T` 3.4.4 G9 | minor | the README row names it |
| The Mix mask texture is read at `streams.TexCoord` by the compose graph: it must be the same tile | `R 6.8` | none | keep |

```hlsl
// Before (C:19, 31)
float2 CompositionUV() { return TileToCompositionUV(streams.TexCoord); }
float2 cuv = mul(float4(CompositionUV(), 0, 1), Transform).xy;

// After, as SpikeFilterBase of S1: the integer path, then a transform around the composition center with the composition aspect.
float2 CompositionUV() { return (float2(CompositionTexelIndex(streams.TexCoord, ViewSize)) + 0.5) / CompositionResolution; }
float2 Aspect() { return float2(CompositionResolution.x / CompositionResolution.y, 1); }
float2 TransformedUV()
{
    float2 centered = (CompositionUV() - 0.5) * Aspect();
    return mul(float4(centered, 0, 1), Transform).xy / Aspect() + 0.5;
}
```

### 2.5 Color space

Conclusion: the six cores follow the color rule of the report (`R 6.9`). The two open points, the gradient strip and the Blend stage,
are closed.

| Finding | Evidence | Severity | Closed by |
|---|---|---|---|
| `ValueRead`, `BandSelect`, `Keying` and `ColorGrading` encode at the start and decode at the end. Exposure runs in linear light. One luma, Rec.709 on encoded values | `C:86, 300-303, 320-336` | none | keep |
| The strip of `GradientLookup` has no color space. A lerp inside the strip is perceptual by rule 2; the GPU filters a decoded sRGB texture in linear | `C:131-149`; `R 6.9` | changes a sketch | the patch bakes 256 texels in sRGB, encoded; the GPU interpolation between two baked texels is small. Step 3.6 checks it on the real strip |
| The common Blend stage runs on linear values. Rule 2 lists the Photoshop blend modes as perceptual | `C:35`, `R 6.9`; `CMiX.Engine/shaders/CMiXBlendOperations.sdsl` | changes a sketch | the decision "the Blend stage" (section 1): light modes linear, pivot and component modes encoded |
| The old luma weights differ: Rec.601 in Keying_Luma and Dots, 0.33 in Hatch_Cross and Colorama | `AddonShaderUtils:49`, `F/Dots:36`, `F/Hatch_Cross:25` | minor | expected; the README row names it |
| `[Color] compose ComputeColor KeyColor` arrives premultiplied. With alpha 1 it is the plain color | `C:296`; `R 6.9` | minor | keep |
| Mosaic lerps the Outside color and the cell color in linear light at the soft edge | `C:347` | none | correct: an edge antialias is linear |

### 2.6 SDSL facts

Conclusion: the base mechanisms exist. Six names in the sketches were wrong or not settled: `SampleWithMode`,
`ColorUtility`, `LinearClampSampler`, the BlendMode and Orientation strings, and the Sample Mode values. All six are closed
by section 1 and the spikes. The 8.0 shader sources are on no disk; the facts come from the 7.1 and 7.2 installs.

| Fact in the sketch | Verdict | Evidence |
|---|---|---|
| `abstract` methods in a mixin, implemented in the child | true. The child writes a plain method; `override` is a compile error (S1) | `VLS/TextureFX/Filters/FilterBase.sdsl:7`; `MixerBase.sdsl:6`; `TFX/Filters/Glow/GlowBase.sdsl:52`; 219 plain `Filter(` children |
| `FilterBase` reads the input once and lerps with a `Control` pin, a `compose ComputeFloat4` with `[Default(1, 1, 1, 1)]` | true. The uber base does not use `FilterBase` | `FilterBase.sdsl:3-13` |
| `MixerBase` holds `Fader` (default 0.5) and `abstract float4 Mix(float4 tex0col, float4 tex1col, float fader)`; it reads `InTex0` and `InTex1` | true. The uber mixer base is on `TextureFX` with `Texture1`, as the filter base | `VLS/TextureFX/Mixers/MixerBase.sdsl:3-13` |
| `TextureFX : ImageEffectShader, Camera, ShaderUtils` with `InTex0()` = `Texture0.SampleLevel(Sampler0, streams.TexCoord, 0)` | true | `VLS/TextureFX/TextureFX.sdsl:1-6` |
| `SampleWithMode(Texture2D, float2, int)` | false: 0 hits. The real functions are `SampleCubicBSpline(tex, sampler, uv)` (4 reads) and `SampleCubicCatmullRom(tex, sampler, uv)` (9 reads) in `TextureUtils`; Point and Linear are `Sample` with `PointSampler` or `LinearSampler` | `VLS/Common/TextureUtils.sdsl:42, 158`; `TFX/Filters/Distortion/Transform_TextureFX.sdsl:18-23`; `VLS/TextureFX/Utils/Resize_TextureFX.sdsl:12-17` |
| `[EnumType("VL.Stride.Shaders.ShaderFX.SampleMode")]` with four values | the type has three values: Sampler 0, CubicBSpline 1, CubicCatmullRom 2. `ResizeInterpolationType` has NearestNeighbor, Linear, CubicBSpline, CubicCatmullRom | the metadata of `VL.Stride.Runtime.dll` (7.2); `Resize_TextureFX.sdsl:7` |
| `[EnumType("VL.Stride.Effects.Common.BlendMode")]` | the string is used in VL.Addons, but no C# type has that name. The real enum is `VL.Stride.Effects.TextureFX.BlendMode` in `TextureFX.dll` of VL.Addons. An assembly qualifier is allowed: `"...GradientType, TextureFX"` | `D:\GitHub\VL.Addons\VL.Addons.Stride\src\TextureFX\BlendModeEnum.cs:4-7`; `VL.Addons.Stride.vl:12827`; `Gradient_CMiX_TextureFX.sdsl:20` |
| `VL.Stride.Effects.Common.Orientation` | no such type. The real enum is `VL.Stride.Effects.TextureFX.EffectOrientation` | `src/TextureFX/OrientationEnum.cs:4-7` |
| `LinearToSRgbPrecise` and `SRgbToLinearPrecise` in `ColorUtility` | they exist as `float4` functions in `AddonColorUtility` (VL.Addons) and `ColorUtilityTemp` (VL.Stride). S1 used `AddonColorUtility` | `AddonColorUtility.sdsl:1, 40, 52`; `VLS/Common/ColorUtilityTemp.sdsl:1, 40, 52` |
| `BlendOperations` with `Blend(float4 c0, float4 c1, float fader, bool computeAlpha, int type)` | true, in VL.Addons. It declares a method `ComputeAlpha`; a pin `bool ComputeAlpha` next to it compiled in S1 | `M/BlendOperations.sdsl:1, 8, 16, 77`; `CMiX.Engine/shaders/CMiXBlendOperations.sdsl:32` |
| `[Default(...)]` on a `compose ComputeFloat` pin | true | `FilterBase.sdsl:3`, `MixerBase.sdsl:3`, `TFX/Mixers/Blend/BlendMixer_TextureFX.sdsl:8` |
| A `compose ComputeFloat4` fed by a texture sampler in the patch | true by type: the ShaderFX node `SampleTexture` is a `ComputeFloat4` that samples a texture. Step 3.6 runs it on Mix | `VLS/ShaderFX/Texture/SampleTextureFloat4.sdsl:1-11`; `VL.Stride.Rendering.ShaderFX.vl:5877` |
| The pin name of an extra `Texture2D` | in a filter, the texture pins are named by position: `Input`, `Input 2` (S3). In a source, `stage Texture2D GradientTexture` keeps the name "Gradient Texture" | S3; `TFX/Sources/Halo_Gradient_TextureFX.sdsl:23`; `help/Sources/Reference Halo (Gradient).vl:24-25` |
| A missing texture on a pin reads 0 or white | settled in step 3.6 | |
| `[DontConvertToLinearOnRead]` per pin | true, per shader or per texture by name: `[DontConvertToLinearOnRead("Texture1")]`. A name that is not `TextureN` is settled in step 3.6 | `TFX/Filters/Distortion/Displace_TextureFX.sdsl:4`; `VLS/TextureFX/Utils/PassThrough_TextureFX.sdsl:3-5` |
| `ViewSize`, `Texture0TexelSize` | used in 125 and 8 files; declared in `Camera` and `Texturing`, both on no disk | `TFX/Filters/Blur/BlurPerfector_TextureFX.sdsl:20` |
| The 10 mixin names and the 3 base names | free in VL.Addons and in the 7.2 packs. `BlendOperations` is taken (VL.Addons) | `grep "shader <Name>"` on both trees |
| The version segment: `CMiXThreshold_TextureFX.sdsl` is the node "CMiXThreshold"; `Threshold_CMiX_TextureFX` is "Threshold (CMiX)"; `_Internal` sets the aspect and leaves the name | true by the shipped pairs | `ASCII_CMiX` is "ASCII (CMiX)" in `CMiX_ENGINE.Definitions.vl:11591`; `Halo_Gradient` is "Halo (Gradient)"; `DirectionalBlur_Pass0_Internal` is "DirectionalBlur (Pass0)" (`VL.Stride.TextureFX.vl:21`) |
| `struct` with a method that returns it | true (S1) | `FakeAtmosphere_DrawFX.sdsl:47-52`; S1 |
| `[TextureSource]` on the class gives the source category | true (S1) | `TFX/Sources/Halo_Gradient_TextureFX.sdsl:4`; S1 |

### 2.7 Performance

Conclusion: a color file reads once more than its old shader (the strip, or Alpha From). Mosaic reads twice like the old
Tiles. Whether the compiler drops the `InTex0()` of the base when a core reads elsewhere is measured in step 3.6. A
dynamic branch replaces the "skip the second read" fix of the report, because that fix changes the result where the
effect has alpha below 1.

| Uber (sketch) | Reads per pixel | Loops | Old shaders it replaces, reads |
|---|---|---|---|
| Threshold | input, strip: 2 | none | 1 (Threshold, Pulse, Shadows, Midtones, Highlights, Keying_Luma), 2 to 3 (Keying_Channel) |
| GradientMap | 2 | none | 1 (GradientMap, TriColor), 2 (Wave_Display, Colorize, MapColor), 1 + buffer loop (Colorama) |
| SetAlpha | input, Alpha From: 2 | none | 1 (SetAlpha, UnPremultiply) |
| Keying | 1 | none | 1 (Keying_Chroma), 2 (ThresholdDiscard) |
| ColorGrading | 1 | none; one HSV round trip, four `pow` | 1 each |
| Mosaic | input (the base), the cell read: 2 | 4 (the lattice search, math only) | 2 (Tiles, Dots, LumaDots, Mosaic, Hatch_Line), 1 (Hatch_Square, Hatch_Cross), 4 to 5 (Halftone 3, Hexagonize) |
| every filter with Transform | 1 (Linear), 4 (BSpline), 9 (CatmullRom) for each read above | | 1, 4, 9 (Transform) |
| every file | the Blend switch of 41 cases on a uniform | | the Blend node only |

The "common read" fix of the report (`R 6.2`): skipping `src` when Mix is 1 and Blend Mode is Normal changes the result when
`fx.a` is below 1, because Normal composites over the source. The base reads `InTex0()` once and lerps with Mix; a core that
reads at another position reads once more, as the old Tiles does. Step 3.6 measures whether a dynamic branch on Mix and
the Blend Mode saves anything.

### 2.8 What the next project must cover

Conclusion: the preparation covered the shaders. These points are out of the scope of this plan and go to the plan of
the CMiX integration.

| Gap | What is missing | Note for the next plan |
|---|---|---|
| The Studio card | Mockups for 6 files. The `PanelFilter` header holds Blend (IsEnabled, Opacity, Blend Mode). No Channels control, no Mask, no Transform, no Sample Mode, no Preset menu | a shared header: Opacity, Channels (a new `TogglesChannels` control), Mask, Transform, Sample Mode, Preset. The engine builds Mix from Opacity, Channels and Mask |
| The engine classes | One VL class per filter in `CMiX_ENGINE.Definitions.vl`, hand patched (Threshold at line 14916) | the owner patches them; each README row gives the pin map |
| Presets as a CMiX feature | "An old shader becomes a preset" has no home in CMiX: defaults live in the model (`docs/DEVELOPMENT.md:40-44`) | a `...Presets` static class per filter, one named model per preset; a Preset menu on the card |
| The Core names | CMiX has `Threshold`, `SetAlpha`, `Blend` as Core types and views with other pins; the engine nodes reference the Core type by full name (`CMiX_ENGINE.Definitions.vl:14961`) | a legacy rename with a `LegacyTypeNames` entry (`IControlModelJsonConverter.cs:17-30`) |
| The Core enums | `CMiX.Core.Texturing.BlendMode` held the same 41 names as `CMiX.Shaders.BlendMode` | Done 2026-12-01: Core uses `CMiX.Shaders.BlendMode`; the engine patch names the type in its new category |
| Saved projects | 22 filter types with their JSON keys. A new shape under the old name breaks `ProjectFileCompatibilityTests` | a converter per old type; the sample project `Pouet.cmix` runs the test |
| The switch of the engine | the 16 `_CMiX` copies are wired in the engine patch | the engine moves to the new nodes, then phase 9 removes a copy |
| UI kit | the card changes make entries out of date | the steps name the entries |

## 3. Plan

Conclusion: nine phases. Phases 1 and 2 are done. Phase 3 builds the package, the foundation and the first file,
Threshold, in one go. Phases 4 to 6 add the uber files in the order of risk. Phase 7 adds the own files. Phase 8
documents. Phase 9 removes the copies when the owner says so. Every step is one commit; the build and the tests of tier 1
pass at every commit. The owner tests every shader by hand in vvvv; a Claude session cannot run vvvv.

Complexity: 1 Sonnet subagent, 2 to 4 Opus subagent, 5 the main agent.

What the owner tests by hand in vvvv, for every file: the compile on 8.0-0123 and on the build of the engine, the
comparison with the old node, the timing, and the four tile tests (identity, two overlapping tiles subtracted, the pad at
zero, the mip alignment). What a test checks alone: the text rules on the `.sdsl` files, the enum order, the build of the
package. VL.TestFramework is not in the 8.0 install; a compile check by test is not settled.

### Phase 1: decisions (done)

The record is section 1. Commit: `Records the decisions of the uber plan`, with this file.

### Phase 2: spikes (done)

S1 and S8 ran in `D:\scratch\CMiX\uber-spikes` on 2026-12-01; the results are in section 1.1. The folder is throwaway.
The owner shortened the process after S8: the other spike questions are settled on the real Threshold file of step 3.6.

### Phase 3: foundation and the first file

| Step | Goal | Files | Complexity | Test | Owner checks in vvvv | Commit |
|---|---|---|---|---|---|---|
| 3.0 | The C# project `CMiX.Shaders`: the folder, the `.csproj` with `ImportAsIs`, net10.0, the `lib` output; the reference from a vvvv document as a project dependency. Done; a first try as a vvvv package with a `shaders` folder was undone on 2026-12-01 | `CMiX.Engine/csharp/CMiX.Shaders/**` | 2 | the solution builds | the project loads in vvvv | `Adds the CMiX.Shaders package` |
| 3.1 | The enums of section 1 in `CMiX.Shaders/src`, one type per file; a test that pins the order of every enum, and the `BlendMode` order against the copy of `CMiXBlendOperations` in the package, as `BlendModeShaderTests` does | the enum files, `CMiX.Core.Tests/ShaderEnumTests.cs` | 1 | `ShaderEnumTests`, `OneTypePerFileTests` | the pin `Read` of Threshold shows Luma to Length | `Adds the enums of the uber shaders` |
| 3.2 | `ShaderRuleTests`: text rules on every file under `CMiX.Engine/shaders/TextureFX` and `CMiX.Engine/shaders/TextureFX`: a tile texture read uses `LinearClamp` or Clamp; `ViewSize` appears only inside `CompositionTexelIndex(`; a source lists `ScreenTile` in its base; no `override` on `Core`; the `Read` switch of `CMiXValueRead` matches the enum | `CMiX.Core.Tests/ShaderRuleTests.cs` | 2 | `ShaderRuleTests` passes on the 16 copies | nothing | `Adds the text rules of the shaders as a test` |
| 3.3 | The shared mixins in `CMiX.Engine/shaders/TextureFX/Common/`, functions with arguments and no pin (S8), the CMiX prefix: `CMiXColorSpaceMath` on `AddonColorUtility`, `CMiXValueRead`, `CMiXBandSelect`, `CMiXGradientLookup`, `CMiXShapeDistance`, `CMiXLatticeCells` (the grid rotation used, the grid centered), `CMiXKernelReduce` (min, mean, max; a mip level), `CMiXNoiseHash`, `CMiXPolarCoords`, `CMiXFaderTwoInputs`; the copies of `TileParams`, `ScreenTile` and `CMiXBlendOperations` with the encode branch of the Blend decision | `Common/*.sdsl` | 4 | `ShaderRuleTests` | the nodes compile; no node appears for a mixin | `Adds the shared mixins of the uber shaders` |
| 3.4 | The three bases on `TextureFX`, as `SpikeFilterBase` and `SpikeSourceBase` of S1: the integer path; the Transform around the composition center with the aspect, the identity set in the shader (added 2026-12-02, step 5.3: y points up in the Transform, as the VL Transform node and `TransformTexture_ShaderFX`, so one matrix means the same everywhere; a unit is one composition height); Mix as the one lerp on a filter and a mixer, with the alpha of the core (the alpha decision); no Input, Mix or Blend on a source; the Blend through `CMiXBlendOperations`; the Sample Mode through `TextureUtils`; a `LinearClamp` sampler declared in the base; `Core` without `override` | `Common/CMiXFilterBase.sdsl`, `CMiXSourceBase.sdsl`, `CMiXMixerBase.sdsl` | 4 | `ShaderRuleTests` | the identity at the full tile; the sub rectangle on a source | `Adds the three bases of the uber shaders` |
| 3.5 | The test patch of the owner, described in the README: old node and preset side by side, the difference, the frame time, the four tile tests of the README | `CMiX.Engine/shaders/TextureFX/README.md` section "Uber test patch" | 1 | none | the template runs on Threshold against the old Threshold | `Documents the test patch of the uber shaders` |
| 3.6 | `CMiXThreshold_TextureFX.sdsl`: Read, Low, High, Softness, Blur (a mip level), Invert, the gradient strip as `Input 2`, Cycles, Phase; the README row; the preset table: Threshold, Pulse, Keying_Luma, Shadows, Midtones, Highlights, Keying_Channel. The open spike points are answered here and recorded in section 1.1: the enum pins and a restart, an unconnected strip, `[DontConvertToLinearOnRead("Name")]`, Mix fed by a texture sampler, the four sample modes, the GPU timing method and its noise, the cost of the strip read and of the `ValueRead` switch, whether the compiler drops an unused read | `Filters/CMiXThreshold_TextureFX.sdsl`, the README | 3 | `ShaderRuleTests` | a picture in, the threshold out; a grey ramp cuts at 0.5; Mix 0.5; Multiply; a translation; the strip connected and not; the timing against the old Threshold; the four tile tests (G2, reach 0) | `Adds the Threshold uber shader` |

### Phase 3, the patch side: the owner patches, the agent guides

The engine is the work of the owner (decision of 2026-12-01). These steps run in vvvv, one at a time, with the agent
as the guide. The audit `shader-audit.md` (2026-12-02) gives the reasons: section 1 for the pipeline facts, section 5
for the color space.

| Step | What the owner does in the patch | What to look at | Why |
|---|---|---|---|
| P1 | An `Info (Texture)` on the output of every source class (Texture, the video player, Liquish, Gradient, CheckerBoard, GradientMesh) | the format is a `_Float` or a `_SRgb` one; a plain `_UNorm` is a finding | a plain UNorm texture runs every filter on encoded values, nothing decodes it (audit 5) |
| P2 | A source with a 50 % grey color pin, a pipet on a float output | 0.214 in a float texture, 128 in an sRGB texture | a color pin must arrive linear |
| P3 | The `Threshold` class of the engine: the Core members Read (`CMiX.Shaders.Read`), Low, High, Softness, Blur, Invert, Cycles, Phase into the pins of the `CMiXThreshold` node; the Core `Ramp` baked into a strip of 256 by 1 texels on Input 2, with its mip chain (Soften of GradientMap reads the mips of the strip; the node asks mips for the input only) | the strip format is `R8G8B8A8_UNorm_SRgb`; the stops lerp in encoded values at the bake; the default ramp gives black to white on the old Threshold image | a plain UNorm strip shows a mid grey stop at 21 % (audit 5) |
| P4 | The five `BlendMode` nodes of the patch (four in the definitions, one in the main document) on `CMiX.Shaders.BlendMode` | no red node; the modes of a saved project keep their names | the Core enum is gone since 0f48c2510; the integers are the same |
| P5 | The test patch of step 3.5 on Threshold: the old node and the new one side by side, the difference, the frame time, the four tile tests | the acceptance list of `shader-audit.md` section 4 shows nothing | the gate of phase 4 |
| P6, per wave step | The Core filter class of the engine on the new node: the old VL.Addons node goes, the pins of the new one come from the Core members, Mix from Opacity and Blend Mode from the Blend card | the Blend card works for that filter for the first time | the card is read by Pulse and GeometryFX only today (audit 1) |
| P7, with 6.12 | Pulse and GeometryFX on `CMiXBlend` in place of the VL.Addons `Blend` mixer | a half transparent top layer at the right brightness | the VL.Addons `BlendOperations` has the compositing error (audit 1, B4, B5) |

### Phase 4: wave 1, the per pixel files

The lowest risk: no gather, no position. Each step is one file, its README row (category, pad reach, single machine
pins, the presets and what each one corrects) and its preset table. One Opus subagent per step. Each step passes the
comparison and the timing of the owner before the next step starts.

Every step of phases 4 to 7 carries two more inputs in its brief: the row of its file in `shader-audit.md` section 4,
the defects of the old shader it must not repeat, and the color space rule of section 5, with the line that says which
of its pins are a level (encoded) and which are light (linear). The step is done when the owner's test patch shows
none of the listed defects.

| Step | File | Presets | Complexity | Test | Owner checks | Commit |
|---|---|---|---|---|---|---|
| 4.1 | `CMiXGradientMap_TextureFX.sdsl` | GradientMap, Wave_Display, Colorama, Colorize (Read Length), TriColor, the 1D modes of MapColor | 3 | `ShaderRuleTests` | as 3.6 | `Adds the GradientMap uber shader` |
| 4.2 | `CMiXSetAlpha_TextureFX.sdsl`, with `Alpha From Space`, Read Average and an Opacity pin | SetAlpha, UnPremultiply, Premultiply | 3 | `ShaderRuleTests` | as 3.6; Alpha From unconnected, as a tile, and as a whole logo on two tiles | `Adds the SetAlpha uber shader` |
| 4.3 | `CMiXKeying_TextureFX.sdsl` | Keying_Chroma | 3 | `ShaderRuleTests` | as 3.6 | `Adds the Keying uber shader` |
| 4.4 | `CMiXColorGrading_TextureFX.sdsl`: Lift, Gamma, Gain as three wheels, Vibrance as a color, a Clamp pin at the end | Vibrance, Clamp exact; ColorGrading, HSCB, Levels, Bias as better presets | 4 | `ShaderRuleTests` | as 3.6; the timing of the chain at the neutral values | `Adds the ColorGrading uber shader` |
| 4.5 | `CMiXQuantize_TextureFX.sdsl`: the Bayer table copied, the pattern from `CompositionTexelIndex`, a Softness pin | Quantize, Dither exact; Posterize, NoiseDithering as better presets | 3 | `ShaderRuleTests` | as 3.6; G4: the pattern continues across the seam | `Adds the Quantize uber shader` |
| 4.6 | `CMiXColorMatrix_TextureFX.sdsl`, `CMiXConvertColor_TextureFX.sdsl` | ColorMatrix, TransformColor, the 16 Invert modes, ConvertColor | 2 | `ShaderRuleTests` | as 3.6 | `Adds the ColorMatrix and ConvertColor uber shaders` |
| 4.7 | `CMiXToneMapping_TextureFX.sdsl`, `CMiXToneMappingChannel_TextureFX.sdsl`, with an Average Luminance pin | the six curves | 2 | `ShaderRuleTests` | as 3.6 | `Adds the ToneMapping uber shaders` |

### Phase 5: wave 2, the position and gather files

| Step | File | Presets | Complexity | Test | Owner checks | Commit |
|---|---|---|---|---|---|---|
| 5.1 | `CMiXMosaic_TextureFX.sdsl`, with a Jitter pin. `LatticeHit` gets an `Index` field (the grid is centered and turned, so `round(Center / Size)` is no longer the index) | Tiles, Mosaic, OldGlass exact; Dots, Halftone 0 to 4, Hatch, ThermalPrinter, LumaDots, Hexagonize, CrossStitch, Crochet as better presets | 4 | `ShaderRuleTests` | the 18 presets; G4 and G5: reach 0.75 Size; Repeat single machine; the pad test | `Adds the Mosaic uber shader` |
| 5.2 | `CMiXGlyph_TextureFX.sdsl`, with a Response pin | ASCII, Halftone textured | 3 | `ShaderRuleTests` | G4, G5, a static atlas; reach one cell | `Adds the Glyph uber shader` |
| 5.3 | `CMiXTransform_TextureFX.sdsl` (the base alone) | Transform, TransformSRT, Translate, Rotate, Scale, AddonCrop | 2 | `ShaderRuleTests` | G5: a move inside the pad continues across the seam; rotation single machine | `Adds the Transform uber shader` |
| 5.4 | `CMiXDisplace_TextureFX.sdsl`, one read, the sources as a chain with Read | Displace, Displace_Normal, Displace_Height, DistortFlow, DisplaceChannel, DisplaceWarp | 4 | `ShaderRuleTests` | G5: reach Amount R; Texture1 the same tile | `Adds the Displace uber shader` |
| 5.5 | `CMiXLens_TextureFX.sdsl` | Twirl, Magnify, PolarToCartesian | 3 | `ShaderRuleTests` | single machine beyond the pad | `Adds the Lens uber shader` |
| 5.6 | `CMiXWave_TextureFX.sdsl`, with an Octave Scale pin | Wave_Warp, DistortSin | 3 | `ShaderRuleTests` | G5, G9: reach Amplitude R | `Adds the Wave uber shader` |

### Phase 6: wave 3, the kernels, the generators and the mixers

| Step | File | Presets | Complexity | Test | Owner checks | Commit |
|---|---|---|---|---|---|---|
| 6.1 | `CMiXBlur_TextureFX.sdsl`: a Mip pin, Reduce with the three accumulators, Reduce By (Channel, Pixel) | AddonBlur passes, BlurNoMips, BlurMips, BlurMax passes, Dilate, Erode | 4 | `ShaderRuleTests` | G3 Mip: reach Radius + 2^Mip; the mip alignment test | `Adds the Blur uber shader` |
| 6.2 | `CMiXMotion_TextureFX.sdsl` | BlurDirectional, BlurRadialPass, BlurFlow, Blur_Radial_3D (the patch projects the point), Glow_Radial with 32 taps | 4 | `ShaderRuleTests` | G5: reach the longest tap; zoom and spin single machine beyond the pad | `Adds the Motion uber shader` |
| 6.3 | `CMiXSpread_TextureFX.sdsl`: Tap Blend, Seed | the three Spread files | 3 | `ShaderRuleTests` | G5: reach Width R | `Adds the Spread uber shader` |
| 6.4 | `CMiXEdge_TextureFX.sdsl`: Charcoal as the fifth method | Edge, Charcoal | 3 | `ShaderRuleTests` | G3 Mip, as `Edge_CMiX` | `Adds the Edge uber shader` |
| 6.5 | `CMiXConvolution_TextureFX.sdsl`, with a Kernel pin | Convolution, HighPass | 2 | `ShaderRuleTests` | G3: reach Radius | `Adds the Convolution uber shader` |
| 6.6 | `CMiXSharpen_TextureFX.sdsl`: UnsharpMask with Combine, Shape and Level Count | UnsharpMask, Sharpen | 3 | `ShaderRuleTests` | G3 Mip | `Adds the Sharpen uber shader` |
| 6.7 | `CMiXNormalMap_TextureFX.sdsl`, with a Shape pin | NormalMap, NormalGlow | 3 | `ShaderRuleTests` | G3 Mip | `Adds the NormalMap uber shader` |
| 6.8 | `CMiXKuwahara_TextureFX.sdsl`: Sectors, a Weight enum | Papari, PolynomalWeighting | 3 | `ShaderRuleTests` | G3: reach Radius; the timing against Papari | `Adds the Kuwahara uber shader` |
| 6.9 | `CMiXNoise_TextureFX.sdsl`, `CMiXFbm_TextureFX.sdsl` | Noise, Grain_Source; Fbm new | 3 | `ShaderRuleTests` | G1, G9: a sub rectangle equals the crop | `Adds the Noise and Fbm uber shaders` |
| 6.10 | `CMiXVoronoi_TextureFX.sdsl` (with Inside and Inside Fade), `CMiXGrid_TextureFX.sdsl` | Voronoi_Border, Voronoi_Dots, Voronoi_Inside; Square, Hex | 3 | `ShaderRuleTests` | G1, G4 | `Adds the Voronoi and Grid uber shaders` |
| 6.11 | `CMiXGradient_TextureFX.sdsl`, `CMiXRectangle_TextureFX.sdsl` | Gradient, AddonHalo, AddonHalo_Gradient; Rectangle_Glow | 2 | `ShaderRuleTests` | G1 | `Adds the Gradient and Rectangle uber shaders` |
| 6.12 | `CMiXBlend_TextureFX.sdsl`, `CMiXWipe_TextureFX.sdsl` | Blend; Blind, Circle_Reveal, Dissolve | 3 | `ShaderRuleTests` | G8: both inputs the same tile | `Adds the Blend and Wipe uber shaders` |
| 6.13 | `CMiXWipeRadial_TextureFX.sdsl`, `CMiXWipeChromatic_TextureFX.sdsl`, `CMiXWipeDrip_TextureFX.sdsl` | Ripple, BandedSwirl; FlyEye; DropFade, Leaking | 3 | `ShaderRuleTests` | G8, G5: reach Amplitude R | `Adds the WipeRadial, WipeChromatic and WipeDrip uber shaders` |

The README table of the uber files, one row per file, with the category and the pad reach (R = CompositionResolution):

| Uber file | Category | Pad reach | Single machine pins |
|---|---|---|---|
| Threshold, GradientMap, Keying, ColorGrading, ColorMatrix, ConvertColor, ToneMapping, ToneMappingChannel | G2 | 0, plus the Transform reach | Transform rotation and scale |
| SetAlpha | G2, Alpha From the same tile or a whole picture | 0 | as above |
| Quantize | G2, G4 (Bayer), G9 (noise) | 0 | as above |
| Mosaic | G4, G5 | 0.75 Size | Repeat, Repeat Scale |
| Glyph | G4, G5, static atlas | one cell | none |
| Transform | G5 bounded | translation times R, plus 1 texel for BSpline and CatmullRom | rotation, scale |
| Displace | G5 bounded, Texture1 the same tile | Amount times R | none |
| Lens | G5 unbounded | the pad | twirl, magnify, polar beyond the pad |
| Wave | G5, G9 | Amplitude times R | none |
| Blur | G3, Mip | Radius plus 2^Mip | none; Mip above Lmax differs |
| Motion | G5 | the longest tap | zoom, spin beyond the pad |
| Spread | G5, G9 | Width times R | none |
| Edge | G3, Mip | as `Edge_CMiX` | none |
| Convolution | G3 | Radius | none |
| Sharpen, NormalMap | G3, Mip | 2^Mip | none |
| Kuwahara | G3 | Radius | none |
| Noise, Fbm, Voronoi, Grid, Gradient, Rectangle | G1, G9 where there is Time or a hash | 0 | none; a hash on a cell edge can differ by one pixel |
| Blend, Wipe | G8 | 0 | none |
| WipeRadial, WipeChromatic, WipeDrip | G8, G5 | Amplitude times R | none |

### Phase 7: wave 4, the own files on the base

Every own file of the report (`R 6.2`) and every "its own file" of section 2.3, on
`CMiXFilterBase`, `CMiXSourceBase` or `CMiXMixerBase`, with its README row. One file per step, complexity 2 for a per
pixel file, 3 for a gather or a generator, 4 for a mixer with a second tile input. The same tests and owner checks as the
waves above. The commit message is `Adds the <Name> shader`. The order: first the files that have a `_CMiX` copy
(ShiftRGB, BubbleNoise, Liquish, Checkerboard, LEDPanel, Gradient_Mesh, MyNoise), then the color files, the warps, the
kernels, the generators, the mixers. HeightShadows is multi pass and stays outside.

| Family | Files |
|---|---|
| Color | PhotoFilm, SiftHSV, BackgroundSubtraction, ColorWaveShaper, Lomograph, ColorEncoder_LUTZ, Scanline, Hatch_FromTexture, ToneMapping_Logarithmic_Drago, ToneMapping_Filmic_U2, MapColor (the 2D lookups), ConvertColorSpace |
| Mosaic | Lego, LEDPanel, CRT |
| Warp | Mirror, Kaleidoscope, Droste, Tunnels, Undistort_OpenCV, CartesianToPolar, TransformColorChannel, ShiftRGB, Anaglyph, Muffy |
| Blur and kernel | BlurGlow, Cartoon, DropShadow, Emboss, Metallica, RemoveGrain, Frost, Kuwahara (the square one), BarrelBlurChroma, Blur_Noise |
| Generator | Liquish, Voronoise, Plasma, QuasiCrystal, Neurons, AddonMandelbrot, AddonElectricity, Gradient_Mesh, Checkerboard, Grain, AddonColor, TexCoord, MyNoise, Lava, BubbleNoise, Voronoi (the Chebyshev one), Pillow |
| Mixer | ColorDistance, Wave (the mixer; its file name needs a word, the warp is `CMiXWave`), Circle_Stretch, Slide, Morph, Blood, Dispersion_Blur, AngularFlow, VerticalFlow, Displace_Echo, Wave_Scrawler, ThresholdDiscard |

Kaleidoscope, Mirror, Droste and Tunnels are unbounded gathers: their README row says single machine, as the Lens pins.
The 45 multi pass and one of a kind files of the report stay outside this plan.

### Phase 8: documentation

| Step | Goal | Files | Complexity | Commit |
|---|---|---|---|---|
| 8.1 | The README rows come with each wave step. This step adds the section on the package, the layers, the enums and the counts of the old files (node files only) | `CMiX.Engine/shaders/TextureFX/README.md` | 1 | `Documents the uber shader layers` |

### Phase 9: removal

Only when the owner says so, and only for a copy whose uber file or own file passes the four tile tests. The switch of
the engine patch to the new nodes belongs to the next project.

| Step | Goal | Files | Complexity | Test | Commit |
|---|---|---|---|---|---|
| 9.1 | One `_CMiX` copy goes, with its README row, one per commit | `CMiX.Engine/shaders/TextureFX/**` | 1 each | `ShaderRuleTests` | `Removes the Tiles_CMiX shader` |
| 9.2 | The end of the plan: the three suites once; the plan and the mockups go as finished work, after the owner says so | `docs/plans/*`, `docs/ui-kit/mockups/uber-*` | 5 | the three suites | `Removes the finished uber plan` |

## 4. Risks

What can still fail after the plan, and where the plan finds it.

| Risk | Found by |
|---|---|
| The build of the engine (2026.8.0-0296) differs from 8.0-0123 in `FilterBase`, the samplers or the enum names; the Stride core shaders were read on no disk | each step compiles on both builds; the Stride sources on GitHub for `ImageEffectShader`, `Texturing`, `ComputeFloat4` |
| A pin whose `EnumType` names no type shows a plain number; the same happens to a package enum when the assembly qualifier is wrong | step 3.6, the Read pin |
| A change of a package enum needs a vvvv restart, which slows every wave step | step 3.6; the enums are complete in step 3.1 before the waves |
| The compiler does not drop the unused `InTex0()`, so every gather reads twice | step 3.6; the timing of Mosaic in step 5.1 |
| CatmullRom costs 9 reads per sample; a default of CatmullRom makes every filter slow | the default is Linear; the timing of step 5.3 |
| The presets that are better, not the same, are not accepted by the operator | the comparison of each wave step shows the difference next to the old node |
| The strip read costs more than the noise at 4K | step 3.6; the fallback is a two color path behind a uniform branch |
| A hash on a cell edge differs by one pixel on two machines (sources) | the overlapping tiles test; the README row names the limit |
| A mip level above Lmax differs per machine in Blur, Edge, Sharpen, NormalMap | the mip alignment test of each kernel step |
| A visible `Linear Clamp` pin on every node invites a Wrap sampler from the patch | the README says to leave it unconnected; the test patch of step 3.5 checks the edge |
| The 64 own files of wave 4 take longer than the 35 uber files | the order of phase 7 puts the files with a `_CMiX` copy first, so phase 9 can start early |

## 5. Questions from the waves, for the owner

Collected while the shader steps ran (2026-12-02). Each one is a small change of a file or a README line, none blocks a step.

| Step | Question | The choice made for now |
|---|---|---|
| 4.1 | A Hue read gives 0 for pure red and the ramp gives the last color at 1: a hue preset needs a strip whose first and last colors are the same. A README note, or a Phase default per read? | a README note |
| 4.2 | An unconnected Alpha From is detected with `GetDimensions` = 0 and falls back to the input alpha. If VL binds a default texture, the fallback does not run (patch step P3 checks it) | the `GetDimensions` test |
| 4.5 | The Quantize shader has no Color Space pin; the mockup lists one (quantize in HSV, HSL, CMYK as the old Posterize). Add the pin with the `ColorSpace` enum? | no pin yet |
| 4.6 | Invert Hue is the complementary hue (Space HSV, Offset 0.5), not the old RGB mirror around the mean, which is listed as RGB rows | the complementary hue |
| 4.7 | Curve 0 Reinhard equals ReinhardModified with a very high White Level. Drop Curve 0? | four curves kept |
| 4.7 | The Reinhard_Modified preset sets White Level 4: the old default 0 divided by zero, 1 leaves the luminance unchanged | 4 |
| 4.7 | The old automatic key (Auto Exposure 2) has no pin; the patch computes it from the measured luminance. A pin instead? | the patch |
| 5.1 | The old Tiles put a cell corner at the composition centre; the lattice mixin puts a cell centre there, as the old Mosaic. The Tiles preset is half a cell off. A grid offset pin, or the shift stays? | the shift stays |
| 5.2 | The glyph atlas is a data texture. `[DontConvertToLinearOnRead("Glyphs")]` on a named texture is not checked in vvvv, so the README tells the patch to load the atlas as plain UNorm. Add the attribute once it is checked? | no attribute yet |
| 5.2 | A coloured tile in Halftone_Textured gives its luma as the coverage. Keep the colour of the tile instead? | the luma |
| 5.4 | The displacement map is read as a picture (encoded values, neutral 128/255), so a mid grey picture map and an 8 bit map are right, and a float data map (a normal or vector texture in a float chain) is wrong. Picture (as now) or data? | a picture |
| 5.4 | Displace has a fifth mode, Radial (the old Displace_Height zoom), and a Step pin for the Height reads. Keep both? | kept |
| 5.5 | RingCount counts the rings per Radius, so Radius changes the ring spacing. Per composition height instead? | per Radius |
| 5.6 | Wave has a Cross pin (the same wave turned a quarter turn, needed for DistortSin) and Sharpness goes to -1 for the triangle. Keep both? | kept |
| 5.6 | Each octave doubles the frequency; the old DistortSin ratio was 2^-Shape. A frequency ratio pin? | no pin |
| 6.1 | The old Dilate and Erode blended toward the picked pixel with a luma threshold; Blur has no Threshold pin, every pixel takes the picked tap. A Threshold pin, or a Threshold node after it? | no pin |
| 6.2 | The flow map of Motion is a vector map in red and green; the old BlurFlow took the slope of a height map. A slope mode as Displace Height? | a vector map |
| 6.4 and every mode pin | Edge Method, ToneMapping Curve, Displace Mode, Blur ReduceBy, Kuwahara Weight, Noise Kind, Voronoi Metric and Output, Grid Shape, Gradient Kind, Wipe Kind, WipeRadial Kind, Sharpen Combine are plain `int` pins with named cases. An enum per mode in `CMiX.Shaders`, with a switch test each, gives the VL node a dropdown. About 14 enums | the owner decides before the enums are added. Answered 2026-12-04: Noise Kind is the enum `NoiseKind` (Value, Gradient, White) for Noise and Fbm, and Fbm renders Value for White |
| 6.6 | The preset Amount factors of Sharpen (2 for UnsharpMask, 60 for Sharpen) are estimates to set by eye in the test patch | estimates |
| 6.7 | The NormalMap preset corrects the red of the old node (its red pointed to the higher side). Keep the corrected red? | corrected |
| 6.8 | The Papari preset uses Sharpness 8 (the weighted mean of the papers); 12 comes near the old pick of the flattest sector | 8 |
| 6.10 | The Voronoi border is the second distance minus the first: cheap, every metric, the line width changes along an edge. The exact border is Euclid only and 25 more hashes | second minus first |
| 6.11 | The Rectangle uses its own exact rounded box distance at Sides 4, so the glow has one width on every side; the other Sides are exact at a square Size only | the exact box |
| 6.11 | The vertical Gradient runs top to bottom, as the old node, while the other pins have y up | top to bottom |
| 6.12 | Wipe Invert reverses the travel of the edge, so Fader 0 still gives A; Softness has two units (heights for the sweeps, mask values for Dissolve and Mask) | as built |
| 6.13 | WipeRadial Kind is Fade or Circle (the mask); Ripple and BandedSwirl are presets of Amplitude and Twist | as built |
| 7 A | LEDPanel shows the whole cell color in every sub pixel, as the old node. A pin for real red, green and blue sub pixels? | as the old node |
| 7 A | WhiteNoise (the old MyNoise) is its own file; it repeats Noise Kind White with a Morph and a grain Size | its own file, as the plan |
| 7 B | Drago and FilmicU2 are own files; as curves of ToneMapping and ToneMappingChannel they would remove the copied exposure line | own files |
| 7 B | Scanline keeps the alpha and has no Alpha Shift; MapColor2D maps Tone and RedBlue onto 0 to 1; SiftHSV replaces by two Amount pins; ConvertColorSpace forces no 16 bit output; Lomograph gates BlackWhite and E6C41 by Effect | as built |
| 7 C | The unbounded warps (Mirror, Kaleidoscope, Droste, Tunnels, CartesianToPolar) and Muffy get the exact input from Amount 0; a value between smears | Amount 0 |
| 7 C | Kaleidoscope: the fold is around Center (the old one around a point off the centre); the control map on Input 2 stays; CRT clamps at the curved corners (Lottes drew them black) | as built |
| 7 D | BlurGlow, Cartoon, Metallica, BlurNoise, ToneMapping, Lens, Wave and others have an Amount pin so the default is the exact input; it overlaps with Mix of the base. Keep Amount, or drop it and set the effect at full strength by default? | Amount kept. Answered 2026-12-04: a filter with no natural zero adds Amount, a color lerp that keeps `src.a` |
| 7 D | Frost hashes the composition texel when Input 2 is empty; Emboss reads the height from Input 2 or the input; BlurNoise reads three paths for its relief (96 reads); RemoveGrain splits Width into Mip, EdgeMip and Falloff | as built |
| 7 E | TexCoord writes R32G32B32A32_Float (a 16 bit float cannot hold a texel position at 4K); Grain defaults to a grey grain | as built |
| 7 F | DisplaceEcho moves B by Speed times (1 - Fader) so Fader 1 gives B exactly; at a long trail the trails move slowly. The other choice is Speed at every Fader, as the old node, which breaks the exact B rule for this feedback file only | exact B |
| 7 F | ThresholdDiscard shows B where the key is (the old node kept A there; the preset uses Invert 1); DisplaceEcho reads its map as data; Blood with Drip 0 equals Slide; WaveScrawler has no pin for the old moving pole | as built |

### 5.1 Open after the simplify plan (2026-12-04)

The simplify plan of the shader library is done (13 steps, 2026-12-04). These items change a picture or need a design. Each one is a question for the owner.

| Item | Question |
|---|---|
| Polar form | CartesianToPolar, Droste, Kaleidoscope and Tunnels write their own `atan2` with four zero angles and units. One shared polar form through `CMiXPolarCoords`? |
| Hue code | The blends Hue, Saturation, Color and Value of `CMiXBlendModes` use `RGBtoHSV` of AddonColorUtility. `RgbToHsv` of `CMiXColorSpaceMath` is a second hue code. One code changes the picture |
| Wrap | ColorWaveShaper `Wrap` is a vector ternary, copies `CMiXGradientLookup.Repeat` (differs at a negative whole number) and shares its name with `CMiXShapeDistance.Wrap` |
| ValueRead | Value and Max give the same number. The enum positions are pinned by a test |
| Gradient, Electricity | Gradient lerps its alpha with `pow(n, 2.2)`; Electricity lerps linear with an overshoot. Outside the one color rule |
| Turns | `CMiXLatticeCells` (one angle, three uses), WipeRadial `Warp` and GradientMesh `Rotation` keep an inline turn; `Turn` fits |
| Cost only | BlurNoise with one walk and `ddx_fine`; Kuwahara with the tap weight once per sample; `CMiXLatticeCells` with a 2 by 2 search; CRT with point reads; `CMiXValueRead` with the HSV work inside the cases; BarrelBlurChroma `pow` per tap; KuwaharaSquare shared taps; the B read of a mixer when the fader does not need it; `InTex0` plus `SampleComposition` at the identity Transform |
| Mode pins | The 23 plain int mode pins against one enum per mode (row 6.4) |
| SPDX | The header on the `.sdsl` files: the rule names `.cs` only |

## 6. The shader facts

The facts of the uber shaders, read in VL.Addons (267 of 268 `.sdsl` files) and VL.StandardLibs (VL.Stride.Runtime).
Section 1 wins over this section.

### 6.1 The rule

An uber shader is one shader file, so one node. VL.Stride cannot hide a pin by an enum value (`ShaderMetadata.cs`). So:

- No enum value turns a pin off. An enum value changes how a pin works, never whether it works.
- An old shader becomes a preset: a set of pin values, not an enum value.
- An operation joins a chain only when it has a neutral value (Contrast 1, Twirl 0, Lift 0). Then all operations are
  always on, as the primary wheels of DaVinci Resolve.
- A pin can be inert while another pin is at its neutral value: Pivot does nothing at Contrast 1. This is allowed.

The merge rule. A merge is allowed only when both hold:

- **The same result.** Every useful result of the old shader comes from the uber shader with pin values. A quirk of the
  old code is not a result (section 1, A result).
- **The same cost.** The uber shader is not slower than the old shader: no extra texture read, no extra pass. Extra math
  must be small. A GPU timing in vvvv decides.

An old shader that fails one of the two keeps its own file on the base (phase 7).

The band of Threshold and Keying: Low to High is fully selected. Softness grows outward, as in the Resolve qualifier.

```hlsl
// Threshold = Low 0.5, High 2, Softness 0.   Shadows = Low -1, High 0.33, Softness 0.15, BlendMode Multiply.
float Band(float v, float low, float high, float soft)
{
    float rise = smoothstep(low - soft, low, v);
    float fall = 1 - smoothstep(high, high + soft, v);
    return low <= high ? rise * fall : max(rise, fall);   // Low above High wraps, for hue
}
```

Low above High wraps the range. Hue Low 0.92, High 0.08 selects the reds. This works for every channel, so Threshold
needs no Hue Center or Width pin: those pins do nothing on the other channels. The colors come from the Gradient texture.

These pins can show no change, but they still work. Another pin, or the image, makes their effect invisible:

| Uber shader | Pin | No visible change while |
|---|---|---|
| every file | BlendMode | Mix is 0 |
| every file | Mix | the result equals the input |
| Threshold | Softness | no pixel value is near Low or High |
| Threshold | Gradient | the Blend Mode is Multiply and the gradient is black to white (a mask) |
| ColorGrading | Pivot | Contrast is 1 |
| ColorGrading | Hue, Saturation, Vibrance | the image is grey |
| ColorGrading | Lift, Gamma, Gain | the color is neutral grey |
| Mosaic | Rotation (shape) | Roundness is 1 and Aspect is 1 (a circle) |
| Mosaic | Star | Roundness is 1 |
| Mosaic | Outside | the shape fills the cell (Sides 4 on a square grid, 6 on a hex grid, Fill 1, Softness 0) |
| every file | Sample Mode | Transform is identity |
| Mosaic | Grid Rotation | the image is one flat color |
| Mosaic | Repeat | Pixelate is 1: each cell takes one color |
| Mosaic | Repeat Scale | Repeat is 0 |
| Mosaic | Mirror | Repeat is 0 and the shape is symmetric (a circle, a square) |
| Quantize | Smooth, Offset | Levels is very high |
| Lens | Center | twirl, magnify, polar and rings are all 0 |
| Displace | Midpoint, MapSmooth, Iterations | Amount is 0 |
| Wave | Shape, Frequency, Phase | Amplitude is 0 |
| Motion | Center | zoom, spin and barrel are 0 |
| Motion | Samples, Decay | every move is 0 |
| Blur | Reduce | Radius is 0 |
| Kuwahara, Sharpen, Edge | every pin | Radius or Amount is 0 |
| Keying | KeyColor | Low and High select nothing |
| SetAlpha | Read | Alpha From is not connected |
| sources | Transform | the move is along the pattern (a horizontal Gradient moved up) |
| mixers | every pin but Fader | Fader is 0 or 1 |

### 6.2 The uber shaders

How: Chain = operations with neutral values. Shared = every enum value reads the same pins. Presets = old shaders are
pin values. Section 6.4 turns most enums of this table into number pins. Phase 7 lists the old shaders that leave this
table for their own file.

| Uber shader | Old shaders it makes | How |
|---|---|---|
| Threshold | Threshold, Pulse, Shadows, Midtones, Highlights, Keying_Luma, Keying_Channel | Presets |
| GradientMap | GradientMap, Wave_Display, TriColor, Colorize, MapColor, Colorama | Presets: Read, Low, High, Cycles, Phase, Softness, one Gradient texture |
| Blend | Blend | Shared |
| SetAlpha | SetAlpha, UnPremultiply, Premultiply (new) | Shared: Alpha From, Read, Alpha Blend, Invert, Premultiply exponent |
| Keying | Keying_Chroma, ThresholdDiscard | Shared: KeyColor, Luma Weight, Low, High, Softness |
| ColorGrading | ColorGrading, HSCB, Vibrance, Levels, Bias, Clamp, Invert (RGB only) | Chain: exposure, levels, lift gamma gain, contrast, hue, saturation, vibrance, invert |
| Quantize | Posterize, Quantize, Dither, NoiseDithering | Shared: Space and Dither, Levels, Smooth, Offset (moves both dither patterns) |
| ColorMatrix | ColorMatrix, TransformColor | Shared: Space, 4 rows |
| ConvertColor | ConvertColor, ConvertColorSpace (sRGB modes) | Shared: Conversion, no other pin |
| ToneMapping | ToneMapping_Reinhard, ToneMapping_Reinhard_Modified, ToneMapping_Exponential, ToneMapping_Logarithmic | Shared: Curve, Exposure, WhiteLevel, LuminanceSaturation. Reinhard is Modified with a high WhiteLevel |
| ToneMappingChannel | ToneMapping_Linear, ToneMapping_Filmic_ALU | Shared: Exposure, MaxValue |
| Mosaic | Tiles, Dots, Halftone (5 modes), LumaDots, ThermalPrinter, CrossStitch, Crochet, Hexagonize, OldGlass, Hatch_Line, Hatch_Square, Hatch_Dot, Hatch_Cross, Mosaic | Presets. Grid: Size, Stagger, Row Height, Grid Rotation. Shape: Sides, Star, Roundness, Aspect, Rotation, Fill, Softness. Size By (the Read list) and Response. Outside color. Pixelate (1 one color per cell, 0 the color of each pixel) makes the Hatch shaders. Repeat, Repeat Scale and Mirror make the old Mosaic: each cell shows a copy of the image |
| Glyph | ASCII, Halftone (textured mode) | Shared: Atlas, Glyph Count, Cell Size, Colorize (0 gray, 1 cell color) |
| Transform | Transform, TransformSRT, Translate, Rotate, Scale, AddonCrop | Shared: Sample Mode, one matrix |
| Lens | Twirl, Magnify, PolarToCartesian, Muffy | Chain around one Center: twirl, magnify, polar amount, rings |
| Displace | Displace, Displace_Normal, Displace_Height, DisplaceWarp, DistortFlow, DisplaceChannel, ShiftRGB, Anaglyph | Shared: Source (vector RG, luma radial, luma angle, luma gradient), Amount, Midpoint, MapSmooth, Iterations, Amount per channel |
| Wave | Wave_Warp, DistortSin | Shared: Shape, Frequency, Amplitude, Phase, Iterations |
| Blur | AddonBlurPass1, AddonBlurPass2, AddonBlurPass3, BlurNoMips, BlurMips, BlurMax_Pass0, BlurMax_Pass1, BlurMax_Pass2, Dilate, Erode | Shared: Pattern, Reduce (sum, max, min), Radius |
| Motion | BlurDirectional_Pass0, BlurDirectional_Pass1, BlurRadialPass, Blur_Radial_3D, Glow_Radial, BarrelBlurChroma, BlurFlow_Pass0, BlurFlow_Pass1, Blur_Noise | Chain: each tap moves by direction, zoom, spin, barrel, flow map and noise, all neutral at 0. Samples, Center, Decay |
| Spread | CircleSpreadSampling, LinearSpreadSampling, RandomSpreadSampling | Shared: Pattern, Count, Center, Width, Phase (the seed for random) |
| Edge | Edge, Charcoal | Shared: Method, Radius, Brightness, Contrast |
| Convolution | Convolution, HighPass | Shared: Kernel, Multiplier, Bias. HighPass = laplace, Bias 0.5, BlendMode Overlay |
| Sharpen | Sharpen, UnsharpMask | Shared: Amount, MinRadius, MaxRadius, Saturation, Gamma |
| NormalMap | NormalMap, NormalGlow | Shared: Method (3x3, mip pyramid), Radius, Depth |
| Kuwahara | Kuwahara, Kuwahara_Papari, Kuwahara_PolynomalWeighting | Shared: Sectors, Radius |
| Noise | Noise, Grain_Source | Shared: Type (8 and Grain), Scale, Offset, Z (the seed of Grain) |
| Fbm | Lava, BubbleNoise | Presets: Octaves 6 or 3 |
| Voronoi | Voronoi_Border, Voronoi_Dots, Voronoi_Inside | Shared: Shape, Time, Size, Width, Fade |
| Grid | Square, Hex | Shared: Shape, CellCount, CellSize, Aspect |
| Gradient | Gradient, AddonHalo, AddonHalo_Gradient | Shared: Shape (linear, ring), Transform, Start, End |
| Rectangle | Rectangle_Glow, Pillow | Presets: Pillow = full frame, Round 0, soft edge |
| Wipe | Blind, Circle_Reveal, Dissolve | Shared: Fader, Softness, mask from a source |
| WipeRadial | Ripple, BandedSwirl | Shared: Center, Frequency, Amount, Speed |
| WipeChromatic | FlyEye, Wave_Scrawler | Shared: Amount, Frequency, ColorSeparation |
| WipeDrip | DropFade, Leaking | Shared: NoiseTexture, Seed, DistortAmount, Amount, Up |

35 uber shaders replace the old shaders of this table. The README of the package counts the node files.

Merge candidates, each read next to the uber shader it could join and checked against the merge rule:

| Old shader | Into | Same result | Same cost | Verdict |
|---|---|---|---|---|
| Grain_Source | Noise | yes: the same hash code, with two colors | yes | **merged**: the noise type Grain. Seed becomes Z |
| Grain | Noise | no: Grain bends its pattern by the brightness of the input | yes | own file. Its pins Amount and GreyScale do nothing in the old shader |
| Checkerboard | Grid | yes, with a Checker pin | no: Grid searches 4 cells and draws a shape, Checkerboard does one test | own file |
| Mirror | Kaleidoscope | yes, at Divisions 1 | no: Kaleidoscope reads its mask texture twice, 3 reads for 1 | own file |
| Voronoise | Voronoi | yes, with Jitter, Blur and Cell Value pins | no: 25 hash reads for every Voronoi user, not 9 | own file |
| CartesianToPolar | Lens | no: Squeeze and Lens have no match | about the same | own file |
| LEDPanel | Mosaic | no: the three sub-cells per LED are lost | not checked | own file |

These merges give a result that is close, not the same. Section 1 (The lost formulas) and phase 7 decide each one:

- Shadows, Midtones and Highlights: the Threshold presets are close to the curve of ColorGradingOperations.
- Invert: only RGB invert. The HSV, HSL and CMYK invert modes go to ColorMatrix.
- ConvertColorSpace: the two custom gamma modes are not in ConvertColor, because their Gamma pin works only in those modes.
- MapColor: GradientMap reads one value, so it does not make the 2D lookups (Hue and Saturation, Hue and Value, Red Blue).
- Colorize, LumaDots, ThermalPrinter, OldGlass, Hexagonize, Crochet: the merged math is close, not identical.

Every TextureFX file of VL.Addons is in this section, by its name or by its group. The files that are not nodes are not
in it: the Common helpers, the `...Base`, `...Operations` and `...Utils` mixins, SampleTextureArrayVector4, and the
DrawFX and ShaderFX files. These files stay outside the package:

- Multi pass and simulation: Fluid, OpticalFlow, ReactionDiffusion, Wave_Iterate, the Glow chain, AutoColor,
  HeightShadows, GenerateShadowMap, LightMap, Perlin_Pass, Perlin_Blend, Feedback, Garbage, FrameDifference, GrowthFlow,
  Average, QueueTexture, RingBufferTexture, Exposure_Auto.
- One of a kind: Median, BlurPerfector, AdaptiveSharpen, CameraMotionBlur, Bump, DeBayer, Seamless, WarpTime,
  GlitchMPEG, LinearDepth, ColorDecoder_LUTZ, Tensor_Sobel.

The merge rule also applies to the design of every uber file:

| Point | What happens | Check |
|---|---|---|
| The common read | The base reads the input once for Mix and Blend. A warp or Mosaic reads the image a second time, as the old Tiles | section 2.7 |
| The chains | A chain runs all its steps, also at their neutral values. The Levels preset of ColorGrading runs the whole grade | math only, no texture read; a GPU timing decides |
| The timing | A test patch times each old shader and its preset on a 4K texture | step 3.6 |

### 6.3 Common stages of every file

The base inherits `TextureFX` and writes its own `Shading()`. Mix is the one lerp. There is no Control pin.

```hlsl
compose ComputeFloat4 Mix;                                              // default (1, 1, 1, 1)
float4 fx = Core(cuv, src);
float4 b  = Blend(src, float4(fx.rgb, 1), 1, ComputeAlpha, BlendMode); // 41 modes
return lerp(src, float4(b.rgb, fx.a), Mix.Compute());                   // per pixel and per channel
```

Mix is a weight for each pixel and each channel: 0 keeps the input, 1 takes the result.

| Connected to Mix in the patch | Result |
|---|---|
| nothing | (1, 1, 1, 1): the full effect |
| (0, 0, 0, 1) | the alpha only |
| (0.5, 0.5, 0.5, 0.5) | half the effect |
| a texture, through a GPU<Vector4> sampler | a mask, per pixel and per channel |
| a texture × (1, 0, 0, 0) | a mask on the red only |

- One pin replaces Mask, Opacity and Write. The patch decides which value of a mask texture counts, so the shader needs
  no Mask channel choice.
- The CMiX card keeps three controls for the operator: Opacity (one amount, the mix knob of Nuke), Channels (four
  toggles R, G, B, A, the channels knob of Nuke) and Mask (a texture). The engine builds the one Mix value:
  `Mask × Opacity × Channels`. Mockup: `uber-channels.html`.
- Read is the input: one value from each pixel, chosen from the Read list. Channels is the output.
- "Where" comes from a Threshold or Keying file into Mix, as the mask input in Nuke.
- A source generates, nothing else: no Input, no Mix, no Blend Mode. A pattern over a picture is a Blend node after the
  source.
- A file that makes a gray value (Threshold, a source, Edge, Hatch) has one Gradient texture pin for its colors, black to
  white by default. A VL node builds the texture from 2, 3 or N colors, linear or spectral.
- Transform and Sample Mode are on every file. Transform moves, turns and scales the read of the input, inside the same
  pass: no extra node and no extra sampling. In a source it moves the pattern. It is the identity by default. Section
  2.4 has the code.

Mockups: open `docs/ui-kit/mockups/uber-index.html`. Its menu opens the shared parts and each uber shader, with a
preview for each preset.

### 6.4 Enums that become pins

A choice that is a shape of one formula becomes a number. The user can then reach every value between the old choices.

| Uber shader | Enum of the old shaders | Pins instead |
|---|---|---|
| Mosaic | Shape (Cell, Square, Circle, Line, Cross, Ellipse) | Sides, Star, Roundness, Aspect. Square = Sides 4. Circle = Roundness 1. Line = Sides 4, Aspect 8. Cross = Sides 4, Star 0.85, Rotation 0.125. Hex cell = Sides 6 |
| Mosaic | Grid (Square, Hex) | Stagger, Row Height. Hex = 0.5 and 0.866. Brick = 0.5 and 1 |
| Mosaic | Size By (Fixed, Max, Luma, Inverted luma) | Size By (the Read list) and Response: 1 by the channel, 0 fixed, -1 inverted |
| Mosaic | Hatch Pattern (Line, Grid, Dot, Cross) | the Mosaic shape pins, and Pixelate: 0 reads each pixel, as the Hatch shaders do |
| Glyph | Color (Cell, Gray) | Colorize, 0 to 1 |
| SetAlpha | Combine (Replace, Multiply, Add, Subtract, Min, Max) | Alpha Blend, the short `AlphaBlend` enum. The full BlendMode is not used: on one channel many of its modes give the same result |
| SetAlpha | Output (Straight, Premultiply, Unpremultiply) and Power | Premultiply, an exponent: `rgb * pow(a, Premultiply)`. 1 premultiplies, 0 is straight, -1 unpremultiplies |
| Keying | Distance (luma, YUV, RGB) | Luma Weight: 0 compares the chroma only, 1 the luma only |
| Quantize | Rounding (Round, Floor, Ceil) | Bias: -0.5 floor, 0 round, 0.5 ceil |
| Quantize | Dither (Bayer, Noise) | Dither Noise: 0 Bayer, 1 noise, a mix of both between |
| Displace | Source (vector RG, luma radial, luma angle, gradient) | a chain: Vector, Radial, Angle and Gradient amounts, each 0 by default |
| Wave | Shape (sine, square, saw, triangle, noise) | Sharpness (sine to square), Skew (triangle to saw), Noise |
| Blur | Reduce (Average, Max, Min) | Reduce, a power mean: -1 min, 0 average, 1 max |
| Spread | Pattern (circle, line, random) | Curve (0 line, 1 circle) and Jitter (0 even, 1 random) |
| Kuwahara | Sectors (4 square, 8 radial) | Sectors (an integer) and Sharpness |
| Voronoi | Shape (border, dots, inside) | Edge: 0 the distance to the point, 1 the distance to the border |
| Grid | Shape (square, hex) | Stagger, Row Height, as in Mosaic |
| Gradient | Shape (linear, ring) | Radial: 0 linear, 1 ring |
| WipeRadial, WipeChromatic, WipeDrip | the two old shaders of each | one number between the two formulas |
| every file | Write (RGBA, RGB, R, G, B, A) | Mix, a float4 weight per channel and per pixel. RGB is (1, 1, 1, 0), alpha is (0, 0, 0, 1). The CMiX card shows it as Channels toggles and Opacity |

These enums stay, because their values are different data or different formulas with no number between them: Read,
ColorSpace, BlendMode, SampleMode, the Convert conversions, the Noise types, the Edge methods, the ToneMap curves.

### 6.5 Standard enums and pin names

Every file uses the same enum for the same idea, with the same values in the same order. The enums live in
`CMiX.Engine/csharp/CMiX.Shaders`, one type per file. Section 1 lists their values.

| Enum | Replaces in the old shaders |
|---|---|
| BlendMode | the plain ints of the Spread shaders |
| Read | `AdjustementWeight` (ColorGrading, 19), the int lists of SetAlpha (13), DisplaceChannel (15), Keying_Channel (6), Pulse, ValueMap |
| AlphaBlend: the BlendMode names of the modes that give a different result on one channel | the Combine ints of SetAlpha |
| ColorSpace | `TransformColorSpace`, `DisplaceColorSpace`, `Common.ColorSpace`: three enums for one idea |
| SampleMode | `ResizeInterpolationType` |
| Orientation | the Horizontal and isHorizontal bools of Gradient, Slide, Morph, Mixer_Drip |

The old shaders use 21 enum types, and many of them use a plain `int` with no `EnumType`, so the user sees a number.

| Standard pin | Meaning | Names in the old shaders |
|---|---|---|
| Amount | strength of the core | Strength, Factor, Magnification, Boost, Shift |
| Softness | width of a soft edge. On a band (Low, High) it grows outward | Smooth, Smoothness, Fade, Feather |
| Size | size in pixels of a cell or a dot | PixelSize, CellSize, StitchSize, NumberOfTiles, FactorXY |
| Radius | reach of a kernel or a falloff | Width, Distance, KernelSize, Size |
| Center | center in uv | Center, Point, Direction (Glow_Radial) |
| Low, High | the range of a value | MaskRange, Threshold, Min, Max |
| Seed | random start | RandomSeed, Seed, Phase (Random spread) |
| Time | animation | Time, Speed |
| Mix, BlendMode | the common stages | Fade, Alpha, Effect, Control, Progress |

### 6.6 Shared parts: SDSL mixins

An uber shader is three layers. Each layer is an SDSL mixin, and a file inherits the mixins it needs.

| Layer | What | Who |
|---|---|---|
| 1. Every file | `CMiXFilterBase`, `CMiXSourceBase` (sources, with `ScreenTile`) or `CMiXMixerBase` | all files |
| 2. Shared parts | the 10 mixins below | some files |
| 3. Own core | `Core`: the few lines that make this shader | one file |

| Shared mixin | Job | Files |
|---|---|---|
| `CMiXColorSpaceMath` | sRGB encode and decode, Rec.709 luma, HSV, Oklab | 11 |
| `CMiXGradientLookup` | a value to a color | 9 |
| `CMiXKernelReduce` | many reads, one result | 9 |
| `CMiXNoiseHash` | random and noise | 9 |
| `CMiXValueRead` | one value from a pixel | 6 |
| `CMiXPolarCoords` | an angle and a radius | 5 |
| `CMiXFaderTwoInputs` | two inputs, from A to B | 5 |
| `CMiXShapeDistance` | a distance to a shape | 4 |
| `CMiXLatticeCells` | a cell id and a cell uv | 4 |
| `CMiXBandSelect` | a soft band of values | 3 |

A mixin holds functions with arguments and no pin. Each file declares its own pins with its own defaults, because a file
cannot declare an inherited pin again (spike S8). `Core` has no `override` keyword (spike S1).
`CMiX.Engine/shaders/TextureFX/Filters/CMiXThreshold_TextureFX.sdsl` shows the form. The matrix of each file and its
mixins is in `docs/ui-kit/mockups/uber-shared.html`. A file inherits a mixin once.

### 6.7 Names

1. Keep the name of the old library when it is clear. An uber shader takes the best-known name of the old shaders it
   replaces: Threshold, GradientMap, SetAlpha, Keying, ColorGrading, ColorMatrix, ConvertColor, ToneMapping,
   ToneMappingChannel, Transform, Displace, NormalMap. Edge, Blur, Sharpen, Kuwahara, Noise, Voronoi, Gradient,
   Rectangle, Blend and Quantize keep their names.
2. Polish only the form: no underscore, PascalCase.
3. Change a name only when it is wrong: two meanings on one card, or a name that says something false.

| Old name | New | Why |
|---|---|---|
| Mosaic: Sample (0 cell center, 1 each pixel) | Pixelate (1 one color per cell, 0 each pixel) | Sample Mode is on the same card |
| the mixin "Many reads" | KernelReduce, "Kernel" | the word of Nuke and TouchDesigner for Convolve |
| the family Cell | Mosaic | the old Mosaic merges into it |

The groups with no one old name are Lens, Wave, Motion, Spread, Wipe, WipeRadial, WipeChromatic and WipeDrip (section 1).

### 6.8 Tiling and the place in CMiX

The uber shaders are in `CMiX.Engine/shaders/TextureFX`, next to `Common/TileParams.sdsl` and `Common/ScreenTile.sdsl`.
They carry CMiX as a prefix with no underscore: `CMiXThreshold_TextureFX.sdsl` is the node "CMiXThreshold". A shader
name must be unique and equals the file name, so the prefix lets the new files live next to the old `_CMiX` copies.
`CMiX_Noise_TextureFX` is not possible: vvvv reads the part after the underscore as the version, and the node is
"CMiX (Noise)". The shared mixins are in `Common/`. The rules of tiled rendering are in `T` section 3.4 and in `RM`.

The rule:

- Every uber file is tile aware. A filter inherits `TileParams`. A source inherits `ScreenTile`, listed last. Grids,
  centers, distances and hashes start from `CompositionTexelIndex`. A sample location goes back to tile UV with
  `CompositionToTileUV`. Sizes in texels come from `CompositionResolution`, never from `ViewSize`.
- A pin that cannot work on tiles stays, because CMiX also runs on one machine. The README marks it "single machine",
  as `TransformTexture_CMiX_ShaderFX`.
- Each uber file has a row in the README table: its category (G1 to G9) and its pad reach.

| Part | On tiles | Why |
|---|---|---|
| Transform on a source | yes | a source computes any position of the composition |
| Transform on a filter: a move smaller than the pad | yes | a bounded gather, its reach is the move |
| Transform on a filter: rotation, scale, a large move | single machine | it reads pixels that another machine renders |
| Mosaic Repeat and Repeat Scale | single machine | each cell reads the center of the composition |
| Mosaic Mirror, Pixelate, the shapes | yes | the reach is half a cell |
| Kernel (`CMiXKernelReduce`) | yes | the reach is Radius |
| Mix as a mask texture | yes | the mask must be the same tile as the input |
| Gradient texture, glyph atlas | yes | a shared static texture |

- `CMiXFilterBase` inherits `TileParams`. The core gets `cuv`, the position in composition UV, and reads with
  `SampleComposition`, which converts back to tile UV. `CMiXSourceBase` adds `ScreenTile`.
- `CMiXShapeDistance`, `CMiXLatticeCells`, `CMiXPolarCoords` and `CMiXNoiseHash` work in composition space. `Center` is a
  position in composition UV.
- `CMiXNoiseHash` hashes `CompositionTexelIndex` in a filter, and `TexCoord` in a source.
- The Mosaic core takes its cells from composition texels, not from `uv * ViewSize`.
- Samplers use Clamp, never Wrap or Mirror, on a tile input.

The old `_CMiX` copies do not change. Their tile fixes go into the uber files and the own files. Phase 9 removes a copy
when its new file passes the four tile tests.

Testing without CMiX: vvvv gamma loads the folder. A test patch per uber shader puts the old shader and the preset side
by side, shows their difference and their frame time, and runs the tile tests of the README: identity, two overlapping
tiles subtracted, the pad at zero, the mip alignment.

### 6.9 Color space

Facts:

- vvvv renders in Linear. The patch user cannot change it (`VLGame.cs` line 65).
- The GPU decodes an sRGB texture (file, video, camera) to linear when the shader samples it. It encodes the output to
  sRGB when it writes it.
- Color pins (`[Color]`, `ComputeColor`) arrive linear. ComputeColor also arrives premultiplied.
- `[DontConvertToLinearOnRead]` and `[DontConvertToSRgbOnWrite]` switch this per file, not per enum value.

About 60 old shaders do perceptual math on linear values:

- Levels, Posterize and Threshold: 0.5 is not mid grey.
- GradientMap and TriColor: the lerp has a dark middle.
- Blend modes such as Overlay and Screen: they are defined on encoded values.
- HSV, HSL and CMYK math, keying ranges, and dot sizes by luma: all of them run on linear values.
- Two luma weights are mixed: Rec.601 and Rec.709.

Correct in the old shaders: blurs, warps, kernels, tone mapping, most sources. Anaglyph and Displace_Height read their
data map as color.

The rule:

1. The working space is linear: texture reads, color pins and output.
2. A perceptual stage (luma, HSV, levels, contrast, steps, dither, threshold, key, gradient lerp) encodes with
   `LinearToSRgbPrecise` at its start and decodes with `SRgbToLinearPrecise` at its end. Its color pins are encoded too.
   Section 1 (The Blend stage) says which blend modes encode.
3. Hue, color distance and gradient lerp can use Oklab.
4. One luma: Rec.709 weights.
5. A data input (displace map, height map, LUT, flow) is read raw with `DontConvertToLinearOnRead` on that pin.
6. The conversion functions live in one shared file: `CMiXColorSpaceMath`, on `AddonColorUtility`.

Reference: DaVinci Resolve Color Management.

### 6.10 Pins that do nothing in the old shaders

| Shader | Pin | When |
|---|---|---|
| ColorGrading | Color | Vibrance, Hue. Contrast reads only Color.r |
| Keying_Channel | AlphaBlur | Alpha, Red, Green, Blue while SourceAlpha is off |
| Halftone | Softness, DotSize, Texture1 | all modes except SoftHalftone, except Textured, only Textured. No defaults (`[Defaul]` typo) |
| ConvertColorSpace | Gamma | all types except 0 and 3 |
| ToneMapping_* (8) | Exposure, KeyValue, AutoExpReact, Texture1 | depends on AutoExposure |
| Lomograph | Effect | BW |
| ColorWaveShaper | Alpha | Linear |
| Posterize | Alpha | CMYK |
| SiftHSV | the replace colors, Texture1, Texture2, NONMatch | each switch hides one; NONMatch is never read |
| Invert | InvertAlpha | always: the return value is dropped |
| Tunnels | Offset | Cylinder |
| Wave_Display | Reset | always |
| Bias | Amount.w | always |
| DisplaceChannel | Displace | always |
| DisplaceWarp | Iterations | always |
| DistortSin | MapSmooth | always |
| BlurFlow_Pass0, BlurFlow_Pass1 | Strength | always |
| Circle_Reveal, Circle_Stretch | Horizontal | always |
| AngularFlow | Offset, OffsetScale | always |
| Glow_Radial | Samples | the `;` after `for(...)` runs the body one time |

### 6.11 Other bugs in the old shaders

- HighPass `offset[8]` uses `step.x` for y.
- CartesianToPolar `Clamp` is inverted (`if (!Clamp) saturate`).
- AutoColor_Internal is a stub that returns red.
- ColorMap and VectorMap hold the same code.
