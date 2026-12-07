# CMiXShaders

This folder contains tile aware TextureFX shaders for CMiX. They are based on shaders copied from VL.Addons. They are for a multi machine projection. Every machine renders one tile of a shared composition, and overlapping projectors show identical texels. The design is in `docs/tiled-rendering.md`.

## Requirements

* vvvv gamma with VL.Stride.
* VL.Addons.Stride 0.5.5 or newer.

The shaders inherit `AddonShaderUtils`, `BlurUtils`, `NoiseFunctions` and `Spectral` from VL.Addons.Stride, and `HappyNoise` from VL.Stride. This repository does not contain copies of these shaders.

## Layers

The uber shaders have three layers: the enum package, the bases and the mixins.

### The enum package

`CMiX.Engine/csharp/CMiX.Shaders` is a C# project. It holds the enums that the pins show as drop downs. A pin binds one with `[EnumType("CMiX.Shaders.Read, CMiX.Shaders")]` on an `int`. To build it, run `dotnet build src` in that folder. The DLL lands in `lib/net10.0`. A vvvv document references `src\CMiX.Shaders.csproj` as a project dependency.

| Enum | What it is for |
|---|---|
| `Read` | The 17 values that a file reads from a color: Luma, a channel, Hue, Saturation, Value, Lightness, Cyan, Magenta, Yellow, Black, OklabL, Max, Average and Length. |
| `AlphaBlend` | The 8 modes that combine two alpha values. |
| `SampleMode` | How a tile read samples: NearestNeighbor, Linear, CubicBSpline and CubicCatmullRom. |
| `Orientation` | Horizontal or Vertical. |
| `TextureSpace` | Where a second input is read: Tile (as Input) or Composition (a whole picture). |
| `BlendMode` | The 41 blend modes of `CMiX.Core.Texturing.BlendMode`, in the same order. |
| `ColorSpace` | The five spaces: RGB, HSV, HSL, CMYK and Oklab. |
| `NoiseKind` | The noise of Noise and Fbm: Value, Gradient and White. Fbm renders Value for White. |
| `DisplaceMode` | The five modes of Displace: Vector, Height, Normal, Direction and Radial. |
| `EdgeMethod` | The five methods of Edge: Sobel, MotorSaw, AieKick, CharcoalTinted and Charcoal. |
| `ReduceBy` | How Blur takes the min or the max: Channel (each channel) or Pixel (the whole tap with the min or the max Read value). |
| `KuwaharaWeight` | The weight of a tap in a sector of Kuwahara: Gaussian or Polynomial. |

### The bases

The bases are in `Common`. A file inherits one base and writes `Core`.

* `CMiXCompositionSpace` holds the space steps: `UVToPosition`, `PositionToUV`, `HeightsToUV` and `TransformUV`. The filter base and the source base inherit it.
* `CMiXTurn` holds the turns: `Turn(v, cycles)` and `AngleToDirection(cycles)`, counterclockwise with y up.
* `IsConnected(t)` of `CMiXTileParams` and `SampleInSpace(t, space, cuv, mip)` of the filter base read an optional second texture.
* `Tap(cuv, offset, mip)` of the filter base reads the input at an offset in composition texels.
* Every tile read uses `TileSampler` of `CMiXTileParams`, the Tile Sampler pin of the node. Unconnected it is Linear Clamp. A Wrap or
  a Mirror sampler wraps at the edge of the tile, so it is for one machine, not for a multi machine setup.

| Base | Pins | Core | Notes |
|---|---|---|---|
| `CMiXFilterBase` | Input, Tile Sampler, Transform, SampleMode, BlendMode, ComputeAlpha, Mix | `Core(cuv, src)` | The core color composites at full coverage. The alpha of the result is the alpha of the core. y points up. A unit is one composition height. |
| `CMiXSourceBase` | Transform. No Input, no Mix, no Blend. | `Core(cuv)` | A file carries `[TextureSource]`. A pattern over a picture is a Blend node after the source. |
| `CMiXMixerBase` | The pins of the filter base, Input B and Fader | `CoreMix` | Input B must be the same tile. B follows SampleMode, as A does. |

### The mixins

The mixins are in `Common` and carry the prefix `CMiX`. The section Shared mixins lists them.

A file follows these rules:

* A file has no `override` on `Core`. `Core` is abstract in the base.
* No `ViewSize` outside `CompositionTexelIndex`.
* A tile read has no wrapping sampler.
* A mode pin is an `int` with named cases, until the enum decision.
* A level encodes at the start and decodes at the end. Light stays linear.
* At the default pins, a filter gives the exact input.
* A filter with no natural zero adds Amount: a color lerp that keeps `src.a`.

## Counts

* `Filters` holds 60 `CMiX` files, `Sources` 21, `Mixer` 17 and `Common` 20 (the bases and the mixins). `Common` also holds `TileParams` and `ScreenTile`.
* The 35 files of the waves 1 to 3 each stand for several old nodes. The preset tables list them.
* Wave 4 added 63 own files.
* The old copies are the `_CMiX` files in the folders: 17 in `Filters` and 9 in `Sources`.
* The old nodes come from VL.Addons.Stride (221 `_TextureFX` files) and from the VL.Stride TextureFX pack.

## Naming

* A tile aware shader carries `CMiX` as the vvvv version segment. The file name is `<Name>_CMiX_TextureFX.sdsl`, for example `Edge_CMiX_TextureFX.sdsl`. vvvv reads this as the node "<Name> (CMiX)", for example "Edge (CMiX)". The old prefix form gave the node "CMiX (Edge)". A hyphen is not allowed in an SDSL identifier, so `CMiX-Edge` is not possible.
* The blur base is `BlurPassBase_CMiX.sdsl`. The blur passes are `BlurPass1_CMiX_TextureFX.sdsl`, `BlurPass2_CMiX_TextureFX.sdsl` and `BlurPass3_CMiX_TextureFX.sdsl`.
* The shader name equals the file name. `TileParams` and `ScreenTile` keep their names.
* The `_Internal` suffix is gone, so every node is visible in vvvv.
* The wrapper patches for the three blur passes and the two HeightShadows passes must use the new node names. These patches are in the CMiX project, outside this repository.

## Shared mixins

`Common/TileParams.sdsl` holds the tile pins and the conversions:

* Pins: `TileOffset`, `TileSize` (the tile rectangle in composition UV) and `CompositionResolution` (the composition size in texels).
* `TileToCompositionUV(tileUV)`: tile UV to composition UV.
* `CompositionToTileUV(compositionUV)`: composition UV to tile UV.
* `TileToCompositionTexel(tileUV)`: tile UV to a position in composition texels.
* `CompositionTexelIndex(tileUV, viewSize)`: the integer composition texel of a tile pixel. The integer math gives the same bits on every machine.

`Common/ScreenTile.sdsl` is the vertex stage remap for sources. It must be the last entry of the inheritance list.

A source adds `ScreenTile` as the last entry of its inheritance list. `ScreenTile` changes `streams.TexCoord` to composition UV in the vertex stage, so the body of the source stays the same. A filter adds `TileParams`, keeps `streams.TexCoord` in tile UV to sample its input, and uses the methods for its position math and its offsets.

`Common/CMiXColorSpaceMath.sdsl` holds the color space conversions of the uber files:

* `ToPerceptual(c)` and `ToLinear(c)`: the sRGB encode and decode. `Luma(c)`: Rec.709.
* `RgbToHsv(c)`, `HsvToRgb(c)`, `RgbToHsl(c)`, `HslToRgb(c)`: on the encoded color.
* `RgbToCmyk(c)` gives cyan, magenta and yellow in xyz and black in w. `CmykToRgb(c)` takes the same `float4`. On the encoded color.
* `RgbToOklab(c)` and `OklabToRgb(c)`: on the linear color.
* `OklabDistance(a, b)`: the distance of two linear colors in Oklab, with the difference of the alpha. Black to white is 1. ColorDistance and ThresholdDiscard use it.
* `FromRgb(rgb, space)` and `ToRgb(c, space)`: a switch on the enum `CMiX.Shaders.ColorSpace`. The fourth component is the black of CMYK, and 0 for the other spaces. The caller gives the encoded color for RGB, HSV, HSL and CMYK, and the linear color for Oklab.

`Common/CMiXLatticeCells.sdsl` holds `Cell(ctex, compositionResolution, size, stagger, rowHeight, gridRotation)`. It gives a `LatticeHit`:

* `Center`: the nearest cell center, in composition texels. A cell center is at the composition center, and the grid turns around it.
* `Local`: the position seen from that center, in composition texels, turned back so that a shape keeps its own rotation.
* `Index`: the column and the row of the cell in the turned grid, an `int2`. Step 5.1 added it for Mosaic: a hash per cell (Jitter) and Mirror start here. With a centered and turned grid, `round(Center / size)` is not the index.

`Common/CMiXShapeDistance.sdsl` holds `Shape(p, sides, star, roundness, aspect, rotation)`: 1 is the edge, below 1 is inside. Step 5.1 did not change it.

`Common/CMiXKernelReduce.sdsl` reduces the taps of a kernel. A file places the taps with `KernelOffset(i, count)`: an offset of 1 is `radius` composition texels. Every tap reads the tile with `SampleLevel` at the level `mip`, so a read clamps at the tile edge.

* `ReduceKernel(t, sampler, cuv, radius, samples, reduce, mip, softness)`: per channel. `reduce` -1 gives the min, 0 the weighted mean, 1 the max. A value between is a lerp of the mean and the end.
* `ReducePixel(..., mip, softness, read)`: as `ReduceKernel`, but the min and the max are the whole tap with the lowest or the highest `ReadValue`: its color and its alpha. Step 6.1 added it for Blur, and `CMiXValueRead` as a base of the mixin.
* `KernelWeight(offset, softness)`: the weight of a tap in the mean. `softness` is the value of a pin, read once per pixel. The default is 1, so the mean of a file that does not override it stays the plain mean. The min and the max take no weight. Step 6.1 added it for Blur.
* `SumKernel(t, sampler, cuv, radius, samples, mip, softness)`: the weighted mean of the taps, with no min and no max. DropShadow uses it.
* `VogelOffset(i, count)`: tap i of a Vogel spiral, at the distance `sqrt(i / count)` and at the angle `i` times the golden angle. Each tap covers the same area. `SmoothFalloff(offset)` gives `(1 - d * d) ^ 2`.

`Common/CMiXNoiseHash.sdsl` holds the integer hash and the noises. The cell corners are integer, so they hash the same on every machine.

* `Hash(p, seed)` and `ValueNoise(p, seed, time)`: the 2D hash and value noise. `ValueNoise` adds `time` to the position.
* `Hash3(p, seed)`: the hash of an `int3`, with z for the time. z 0 gives the value of `Hash`. Step 6.9 added it, and the functions below, for Noise and Fbm.
* `ValueNoise3(p, seed)` and `GradientNoise3(p, seed)`: a value noise and a Perlin style gradient noise from 0 to 1. p.xy is in cells, p.z is the shared time pin, so the noise changes smoothly in time.
* `SmoothNoise(p, seed, kind)`: a switch on the enum `CMiX.Shaders.NoiseKind`. Value is `ValueNoise3`, Gradient is `GradientNoise3`. White has no case: Noise handles it before the call, and the default gives `ValueNoise3`.
* `Fbm(p, seed, kind, octaves, lacunarity, gain, ridged)`: the sum of up to 8 octaves of `SmoothNoise`, divided by the sum of the amplitudes, so it stays in 0 to 1.

`Common/CMiXWipeSweep.sdsl` holds `Sweep(t, length, fader, softness, invert)`: the share of B, 0 to 1, at the place `t` of a travel of the given length. The edge moves from 0 to `length + softness` with a smoothstep shape. `invert` 1 turns the travel end to end. `SweepExtent(direction)` and `SweepPlace(p, direction, extent)` give the length and the place of a travel along a direction. Blood, CircleStretch, ColorDistance, Slide, ThresholdDiscard, Wipe, WipeDrip and WipeRadial use it.

`Common/CMiXCompositionSpace.sdsl` holds the steps between composition UV and a point in heights: y up, 0 at the composition center, a unit is one composition height. `UVToPosition(cuv)` and `PositionToUV(p)` step a point, `HeightsToUV(v)` steps a vector, and `TransformUV(cuv, m)` applies the Transform matrix. `Aspect()` gives the composition aspect. The filter base and the source base inherit it.

`Common/CMiXTurn.sdsl` holds `Turn(v, cycles)` and `AngleToDirection(cycles)`: a turn in cycles, counterclockwise with y up.

`Common/CMiXPolarCoords.sdsl` holds `ToPolar(p)` and `FromPolar(polar)`. p is a point in heights, y up, from the center of the polar frame. x of the polar value is the angle in cycles, 0 to 1, counterclockwise from +x. y is the distance in heights. Lens, PolarToCartesian and Motion use it.

`Common/CMiXLevelColor.sdsl` holds `LevelContrast(n, contrast, bias)`: the contrast and the bias of a level from 0 to 1, as the noise sources apply them. BubbleNoise, Fbm, Lava, Mandelbrot, Neurons, Noise, Plasma, QuasiCrystal, Voronoi, Voronoise and WhiteNoise use it.

`Common/CMiXToneMapSteps.sdsl` holds the steps that the tone mapping filters share: `ExposureScale(exposure, keyValue, averageLuminance)`, `ScaleByLuminance(c, luma, mappedLuma, saturation)` and `FinishToneMap(src, mapped, maxValue, amount)`. ToneMapping, ToneMappingChannel, ToneMappingDrago and ToneMappingFilmicU2 use it.

## Decisions

* **Pin meaning.** A pin that is a fraction of the texture stays a fraction of the composition. At the full tile, the output is identical to the original. A preview at a lower resolution with the same aspect keeps the same pin values.
* **Mip maps.** The tile computation aligns the tiles to multiples of 2^L (64 or 128). The shaders take their LOD from `CompositionResolution`. The alignment step is patch work in the tile computation, outside this repository. Section 2.5 of the documentation specifies it.
* **Integer texel helper.** `TileParams` has `CompositionTexelIndex`. Hashes and grid snapping use it. The HeightShadows jitter patterns are different from the original files.
* **Unbounded gathers.** `Kaleidoscope` and `Transform` have own files now: `CMiXKaleidoscope` and `CMiXTransform`. A rotation or a scale reaches beyond the pad, so they are single machine beyond the pad, as the Shaders rows say. `Texturize_CMiX` is a CMiX original. It is kept and renamed, with no code change.
* **Removal.** A shader that needs no change and exists in VL.Addons.Stride or VL.Stride is removed from this repository. The project uses the package originals. The external includes `BlurUtils`, `ThresholdOperations` and `TextureUtils` need no change, so this repository has no copies.
* **Rename.** Every shader that stays has a new name: no `_Internal`, and `CMiX` as the vvvv version segment. The blur files also drop `Addon`.

## Shaders

Categories: G1 source, G2 per pixel, G3 neighbourhood, G4 position dependent, G5 gather, G7 global statistic, G8 mixer, G9 random or time. "Mip" means that the shader samples a mip level above 0. The reach is in composition texels. `R` is `CompositionResolution`. `max R` is the larger of its two components. The pad of the tile must be at least the sum of the reaches of the chain.

| File | Category | Change | Pad reach (composition texels, R = CompositionResolution) | Compliant |
|---|---|---|---|---|
| `Common/TileParams.sdsl` | Shared mixin | New. Pins and conversions. | n/a | n/a |
| `Common/ScreenTile.sdsl` | Shared mixin | New. Vertex stage remap for sources. | n/a | n/a |
| `Sources/BubbleNoise_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. The neighbour step is one composition texel, `1 / CompositionResolution`. | 0 | Yes |
| `Sources/Checkerboard_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. | 0 | Yes |
| `Sources/Gradient_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. | 0 | Yes |
| `Sources/Gradient_Mesh_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. The aspect comes from `CompositionResolution`. | 0 | Yes |
| `Sources/Liquish_CMiX_TextureFX.sdsl` | G1, G9 | Adds `ScreenTile`. Time comes from the shared pin. | 0 | Yes |
| `Sources/MyNoise_CMiX_TextureFX.sdsl` | G1 | Moved from `Filters/`. Adds `ScreenTile`. | 0 | Yes |
| `Sources/Noise_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. | 0 | Yes |
| `Sources/Voronoi_Border_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. | 0 | Yes. A pixel on a cell edge can differ. |
| `Sources/Voronoi_Dots_CMiX_TextureFX.sdsl` | G1 | Adds `ScreenTile`. | 0 | Yes. A pixel on a cell edge can differ. |
| `Filters/BlurPassBase_CMiX.sdsl` | G3, Mip, G7 at high strength | Adds `TileParams`. The LOD and the offset come from `CompositionResolution`. The offset is divided by `TileSize`. | `0.93 * 2^lod`, plus the mip footprint `2^lod`, with `lod = Strength * log2(max R)` | Yes, exact up to `Strength = Lmax / log2(max R)` |
| `Filters/BlurPass1_CMiX_TextureFX.sdsl` | G3, Mip | Inherits `BlurPassBase_CMiX`. The body is unchanged. | As `BlurPassBase_CMiX` | As `BlurPassBase_CMiX` |
| `Filters/BlurPass2_CMiX_TextureFX.sdsl` | G3, Mip | Inherits `BlurPassBase_CMiX`. | As `BlurPassBase_CMiX` | As `BlurPassBase_CMiX` |
| `Filters/BlurPass3_CMiX_TextureFX.sdsl` | G3, Mip | Inherits `BlurPassBase_CMiX`. The body is unchanged. | As `BlurPassBase_CMiX`, with `lod = 0.75 * Strength * log2(max R)` | As `BlurPassBase_CMiX` |
| `Filters/Edge_CMiX_TextureFX.sdsl` | G3, Mip | Adds `TileParams`. The LOD and the texel size come from `CompositionResolution`. The kernel offsets are divided by `TileSize`. `Charcoal` keeps a step of one texel. | Per axis `rad * R.xy / min(R)`, plus `0.001 * R` (MotorSaw), plus the mip footprint `2^v` | Yes, exact up to Lmax. The AieKick mode (`fwidth`) needs 2^L aligned tiles. |
| `Filters/Dither_CMiX_TextureFX.sdsl` | G4 | Adds `TileParams`. The Bayer and PS1 patterns come from `CompositionTexelIndex`. | 0 | Yes |
| `Filters/Displace_CMiX_TextureFX.sdsl` | G5 bounded, G8 | Adds `TileParams`. The offset is divided by `TileSize`. `LinearSampler` replaces `LinearRepeatSampler`. | `OffsetScale * max(abs(map - Offset)) * R` (819 at the defaults, R = 16384) | Yes. `Texture1` must be the same tile as `Texture0`. |
| `Filters/ShiftRGB_CMiX_TextureFX.sdsl` | G5 bounded | Adds `TileParams`. The offset is divided by `TileSize`. | `0.1 * Shift * R` (164 at the defaults, R = 16384) | Yes |
| `Filters/Tiles_CMiX_TextureFX.sdsl` | G4, G5 | Adds `TileParams`. The grid is in composition space from `CompositionTexelIndex`, centred on the composition centre. The sample goes through `CompositionToTileUV`. | `0.5 * FactorXY` | Yes |
| `Filters/LEDPanel_CMiX_TextureFX.sdsl` | G4, G5 | Adds `TileParams`. The cell grid is in composition space from `CompositionTexelIndex`. The sample goes through `CompositionToTileUV`. | `PixelSize * (1 + 3 * MaskStagger)` | Yes |
| `Filters/ASCII_CMiX_TextureFX.sdsl` | G4, G5, `Texture1` static | Adds `TileParams`. The half resolution grid is in composition space from `CompositionTexelIndex`. The cell sample goes through `CompositionToTileUV`. The glyph lookup in `Texture1` is unchanged. | `2 * gridSize` | Yes. `Texture1` is a shared static glyph atlas. |
| `Filters/Halftone_CMiX_TextureFX.sdsl` | G4, G5, `Texture1` static | Adds `TileParams`. The dot grid is in composition UV from `CompositionTexelIndex`. The `Texture0` samples go through `CompositionToTileUV` with `LinearSampler` instead of `LinearRepeatSampler`. The `Texture1` pattern keeps `LinearRepeatSampler`. | `1.5 * R / NumberOfTiles` | Yes. `Texture1` is a shared static pattern. |
| `Filters/HeightShadows_Pass0_CMiX_TextureFX.sdsl` | G5, G9, no mip (level 0 only) | Adds `TileParams`. The ray marches in composition UV. The height samples go through `CompositionToTileUV`. The jitter seed is the composition texel index. | About `(RayLength + 4.8 * RayJitter) * R` | Yes. Only small `RayLength` and `RayJitter` values fit a pad. `Texture1` must be the same tile. |
| `Filters/HeightShadows_Pass1_CMiX_TextureFX.sdsl` | G5, G9, Mip | Adds `TileParams`. The tap offsets are divided by `TileSize`. The seeds are the composition texel index. The LOD comes from `CompositionResolution`. | `1.25 * ShadowBlurAmount * R`, plus the mip footprint `2^lod`, with `lod` up to `0.25 * log2(max R)` | Yes, exact up to Lmax |
| `Filters/Invert_CMiX_TextureFX.sdsl` | G2 | CMiX copy with more modes than the package shader. No code change. | 0 | Yes |
| `Filters/TexArrayBlend_CMiX_TextureFX.sdsl` | G8, per pixel | Rename only. No code change. | 0 | Yes. All array slices must be the same tile. |
| `Filters/Texturize_CMiX_TextureFX.sdsl` | G4, grid at the tile origin | Rename only. No code change. | n/a | No, unless its input `Texture0` is a shared static texture. |
| `Utils/SetAlpha_CMiX_TextureFX.sdsl` | G2 | CMiX copy. A graph on the `AlphaMask` pin must be tile safe. | 0 | Yes |
| `Filters/CMiXThreshold_TextureFX.sdsl` | G2 | New. The uber file of Threshold, Pulse, Shadows, Midtones, Highlights, Keying_Luma and Keying_Channel | `2 ^ Blur` texels, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXGradientMap_TextureFX.sdsl` | G2 | New. The file of GradientMap, Wave_Display, Colorama, Colorize, TriColor and the 1D modes of MapColor | `2 ^ Blur` texels, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXSetAlpha_TextureFX.sdsl` | G2 | New. The file of SetAlpha, UnPremultiply and Premultiply. Alpha From reads the same tile or a whole picture | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXKeying_TextureFX.sdsl` | G2 | New. The file of Keying_Chroma | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXColorGrading_TextureFX.sdsl` | G2 | New. The file of ColorGrading, HSCB, Vibrance, Levels, Bias and Clamp | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXQuantize_TextureFX.sdsl` | G2, G4 (Bayer), G9 (noise) | New. The file of Quantize, Dither, Posterize and NoiseDithering. The Bayer pattern and the noise come from the integer composition texel, so they continue across the seam of two tiles | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXColorMatrix_TextureFX.sdsl` | G2 | New. The file of ColorMatrix, TransformColor and the 16 Invert modes | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXConvertColor_TextureFX.sdsl` | G2 | New. The file of ConvertColor. ConvertColorSpace keeps its own file, see the ConvertColor presets | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXToneMapping_TextureFX.sdsl` | G2, G7 (the Average Luminance is a pin, a global statistic the patch supplies) | New. The file of ToneMapping_Reinhard, Reinhard_Modified, Exponential, Logarithmic | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXToneMappingChannel_TextureFX.sdsl` | G2, G7 (the Average Luminance is a pin, a global statistic the patch supplies) | New. The file of ToneMapping_Linear, Filmic_ALU | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXMosaic_TextureFX.sdsl` | G4, G5 | New. The file of Tiles, Mosaic, OldGlass, Dots, Halftone 0 to 4, LumaDots, ThermalPrinter, Hexagonize, CrossStitch, Crochet, Hatch_Line, Hatch_Dot, Hatch_Square, Hatch_Cross. The grid is in composition texels, so it continues across the seam of two tiles. Sample Mode sets the read of a Flatten below 1, of the Repeat and of the Jitter, also with no Transform | `0.75 * Cell Width`, plus `0.5 * Jitter * Cell Width`, plus the Transform reach | Yes. Repeat is single machine: the repeat reads across the composition. Transform rotation and scale are single machine |
| `Filters/CMiXGlyph_TextureFX.sdsl` | G4, G5, a static atlas on Input 2 | New. The file of ASCII and Halftone 5. The grid is in composition texels, so it continues across the seam of two tiles. The glyph read is at the texel center of the atlas, so every machine reads the same texel | one cell: `max(Size, Size * glyph width / glyph height)`, plus the Transform reach | Yes. The atlas is a shared static texture, not a tile. Transform rotation and scale are single machine |
| `Filters/CMiXTransform_TextureFX.sdsl` | G5 bounded | New. The base alone: the file of Transform, TransformSRT, Translate, Rotate, Scale and AddonCrop. The read clamps to the edge of the input, as every tile read: no sampler wraps. A Crop is a Transform with Sample Mode NearestNeighbor and a scale | translation times R, plus 1 texel for BSpline and CatmullRom | Yes. Rotation and scale are single machine |
| `Filters/CMiXDisplace_TextureFX.sdsl` | G5 bounded, the Map on Input 2 reads the same tile or a whole picture | New. The file of Displace, Displace_Normal, Displace_Height, DistortFlow, DisplaceChannel and DisplaceWarp. The map is read at the position of the pixel and encoded, so the neutral value is the value the user sees | `1.42 * Amount * (1 + abs(Chromatic)) * R.y`, plus 1 texel for BSpline and CatmullRom, plus the Transform reach. A float map above 1 reaches more | Yes. Mode Radial is single machine: its offset grows with the distance from the composition center. Transform rotation and scale are single machine |
| `Filters/CMiXLens_TextureFX.sdsl` | G5 unbounded for Twirl beyond the pad | New. The file of Twirl, Magnify and Rings. One read of the input, around one Center, in composition heights. The read clamps to the edge of the input: the Mirror and Repeat samplers of the old nodes are gone | Twirl `2 * Radius * R.y`, Magnify `Radius * abs(1 - 2 ^ -Magnify) * R.y`, Rings `abs(Rings) * R.y`, the sum when several are on, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes, while the reach is inside the pad. Twirl, Magnify and Rings beyond the pad are single machine. Transform rotation and scale are single machine |
| `Filters/CMiXWave_TextureFX.sdsl` | G5 bounded, G9 for Noise | New. The file of Wave_Warp and DistortSin. One read of the input, at a position in composition heights. The noise reads the composition position, so it is the same on every machine. The read clamps to the edge of the input: the mirror sampler of Wave_Warp is gone | `(abs(Amplitude.x) + abs(Amplitude.y)) * (1 + abs(OctaveScale) + ... + abs(OctaveScale) ^ (Octaves - 1)) * R.y`, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXBlur_TextureFX.sdsl` | G3, Mip | New. The file of the AddonBlur passes, BlurNoMips, BlurMips, the BlurMax passes, Dilate and Erode. One pass reads up to 64 taps on a disk at one mip level. The old blur is a chain of three passes of 9 taps; one node with more taps replaces it. A chain of three nodes gives the old look of each pass, and its pad reach is the sum of the three reaches. Mip is a level, not a fraction of the size, so every machine reads the same level | `Radius + 2 ^ Mip`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXMotion_TextureFX.sdsl` | G5, Mip, the FlowMap on Input 2 reads the same tile or a whole picture | New. The file of BlurDirectional, BlurRadialPass, BlurFlow, Blur_Radial_3D and Glow_Radial. Up to 64 taps along one path from each pixel, at one mip level: a straight line, a zoom and a spin around Center, and a flow from the map. The map is read once, at the texel center of the pixel | the longest tap: `(abs(Length) + 0.71 * abs(Flow)) * R.y`, plus Zoom `abs(Zoom) * D` and Spin `2 pi * abs(Spin) * D`, with D the distance of the pixel to Center in composition texels, plus `2 ^ Mip`, plus the Transform reach | Yes, while the reach is inside the pad, and exact up to Lmax when the tile origins are multiples of `2 ^ Mip`. Zoom and Spin read across the composition: beyond the pad they are single machine. Transform rotation and scale are single machine |
| `Filters/CMiXSpread_TextureFX.sdsl` | G5, Mip | New. The file of CircleSpreadSampling, LinearSpreadSampling and RandomSpreadSampling. Up to 64 copies of the input around each pixel, at one mip level, folded one by one with Tap Blend: on a line, on a circle or at random places. The random places hash the copy index and Seed. The hash does not depend on the pixel, so G9 does not apply | `Width * R.y`, plus `2 ^ Mip`, plus the Transform reach | Yes, while the reach is inside the pad, and exact up to Lmax when the tile origins are multiples of `2 ^ Mip`. Jitter is the same on every machine. Transform rotation and scale are single machine |
| `Filters/CMiXEdge_TextureFX.sdsl` | G3, Mip, the ramp on Input 2 | New. The file of Edge and Charcoal. Five methods find the edge from taps at Radius composition texels on both axes, at one mip level. The edge value goes through Gain and Threshold and colors the ramp on Input 2. With no ramp, the edge value is a grey. Mip is a level, not a fraction of the size, so every machine reads the same level. AieKick takes the change to the next taps in place of `fwidth` | `Radius + 2 ^ Mip` on each axis, plus the Transform reach. Every method reads at most Radius away on each axis: Sobel and MotorSaw read the corners, `1.42 * Radius` on the diagonal | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Filters/CMiXConvolution_TextureFX.sdsl` | G3, Mip | New. The file of Convolution and HighPass. A 3 by 3 kernel from the pins Row0, Row1 and Row2 weights nine taps at Radius composition texels on both axes, at one mip level. The default kernel gives the exact input. The alpha of the result is the alpha of the input | `Radius + 2 ^ Mip` on each axis, plus the Transform reach. The corner taps are `1.42 * Radius` away on the diagonal | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Filters/CMiXSharpen_TextureFX.sdsl` | G3, Mip | New. The file of UnsharpMask and Sharpen. An unsharp mask over 1 to 7 mip levels: level i reads the mip `i + 1 + Radius` at the pixel, and the detail is the input less the weighted blurs. Combine adds the detail or multiplies by it. Amount 0 gives the exact input. The alpha of the result is the alpha of the input. The levels are mip levels, not a fraction of the size, so every machine reads the same levels | `2 ^ (Levels + Radius)`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ (Levels + Radius)`: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXNormalMap_TextureFX.sdsl` | G3, Mip | New. The file of NormalMap and NormalGlow. The output is a data texture that Displace Mode Normal reads. The height is the encoded read value, and its slope is a Sobel of eight taps at Radius composition texels. Shape adds glow levels: level i of Levels reads at `Radius * 2 ^ i` on the mip `Mip + i`, with the weight `Shape ^ i`. The stored value of an 8 bit sRGB map is `n * 0.5 + 0.5`. The alpha of the result is the alpha of the input | Shape 0: `Radius + 2 ^ Mip` on each axis. Shape above 0: `Radius * 2 ^ (Levels - 1) + 2 ^ (Mip + Levels - 1)`. Plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`, or of `2 ^ (Mip + Levels - 1)` with Shape above 0: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXKuwahara_TextureFX.sdsl` | G3, Mip | New. The file of Kuwahara_Papari and Kuwahara_PolynomalWeighting; the square Kuwahara keeps its own file. Sectors wedges of a disk of Radius composition texels, Samples taps in each wedge at one mip level. The node reads Sectors times Samples taps: 128 at the defaults, 256 at most. The old Papari read 640 taps at its default Radius 16 (8 sectors, 16 rings, 5 angles); the timing against it is a check in vvvv. The alpha is reduced with the color | `Radius + 2 ^ Mip`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Sources/CMiXNoise_TextureFX.sdsl` | G1, G9 | New. The file of Noise and Grain_Source. A value, gradient or white noise between two colors. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock. White hashes the integer composition texel | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float. White is exact |
| `Sources/CMiXFbm_TextureFX.sdsl` | G1, G9 | New. Fbm, new; Lava and BubbleNoise keep their own files. A sum of up to 8 octaves of a value or gradient noise, plain or ridged, between two colors. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXVoronoi_TextureFX.sdsl` | G1, G9 | New. The file of Voronoi_Border, Voronoi_Dots and Voronoi_Inside. A cellular noise between two colors: one point per cell from the integer hash of the cell, the nearest and the second nearest point of the 3 by 3 cells around the pixel. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXGrid_TextureFX.sdsl` | G1, G4 | New. The file of Square and Hex. The lattice of `CMiXLatticeCells` in composition texels, centered on the composition center: lines on the cell borders, a dot in each cell or a flat value per cell | 0 | Yes. In Cells, a cell edge can move by one pixel between two machines: the index of a cell is the floor of a float |
| `Sources/CMiXGradient_TextureFX.sdsl` | G1 | New. The file of Gradient, AddonHalo and AddonHalo_Gradient. A linear, radial, angular or diamond position from the composition position, between two colors or along the ramp strip | 0 | Yes |
| `Sources/CMiXRectangle_TextureFX.sdsl` | G1 | New. The file of Rectangle_Glow; Pillow keeps its own file. A rectangle, a polygon or an ellipse with a glow outside its edge, in composition heights | 0 | Yes |
| `Mixer/CMiXBlend_TextureFX.sdsl` | G8 | New. The file of Blend; the node of Pulse and GeometryFX after patch step P7. Blends input B over input A with Mix Mode. Fader 0 gives the exact input A | 0 | Yes. `Texture1` must be the same tile as `Texture0` |
| `Mixer/CMiXWipe_TextureFX.sdsl` | G8, G9 (Dissolve) | New. The file of Blind, Circle_Reveal and Dissolve. A mask from 0 to 1 per pixel lerps from A to B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | 0 | Yes. `Texture1` must be the same tile as `Texture0`. Dissolve hashes the integer composition texel, so it is exact |
| `Mixer/CMiXWipeRadial_TextureFX.sdsl` | G8, G5 | New. The file of Ripple and BandedSwirl. A and B read at a position that moves around Center: rings along the radius and a turn in bands. A takes the move with the weight Fader, B with the weight Fader - 1. Kind Fade lerps A and B by Fader, Kind Circle by the circle of Wipe, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Amplitude) * R.y`, plus the turn of Twist: up to `2 * D * sin(min(pi * abs(Twist), pi / 2))` with D the distance of the pixel to Center in composition texels, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Twist grows with the distance to Center: beyond the pad it is single machine. Transform rotation and scale are single machine |
| `Mixer/CMiXWipeChromatic_TextureFX.sdsl` | G8, G5, G4 | New. The file of FlyEye; Wave_Scrawler keeps its own file. Hexagons of Size composition texels, centered on the composition center, magnify about their centers: A with the weight Fader, B with the weight 1 - Fader. Red and blue read at their own zoom: six reads. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | one cell: `0.58 * Size`, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. A cell edge can move by one pixel between two machines: the cell of a pixel comes from a float position. Transform rotation and scale are single machine |
| `Mixer/CMiXWipeDrip_TextureFX.sdsl` | G8, G5, G9 | New. The file of DropFade and Leaking. The edge of Wipe Linear, with a lag from a value noise across the wipe, so the edge drips. Stretch pulls A ahead of the edge toward it, with one read. The mask lerps A and B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `Stretch * R.y`, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach. Noise moves the edge, not a read | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. The noise reads the composition position, so it is the same on every machine. Transform rotation and scale are single machine |
| `Filters/CMiXShiftRGB_TextureFX.sdsl` | G5 bounded | New. The own file of ShiftRGB. Red, green and blue read the input at their own offset along Angle, in composition heights: three reads. Hue turns the hue of each read before the split and back after it, on the encoded color. Shift 0 gives the exact input | `abs(Shift) * max(abs(ChannelFactors)) * R.y`, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Sources/CMiXBubbleNoise_TextureFX.sdsl` | G1, G9 | New. The own file of BubbleNoise. The sum of Octaves octaves of the absolute value of the gradient noise of `CMiXNoiseHash`, at the position of Fbm, between two colors. Four neighbour taps Softness composition texels away soften the creases. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXLiquish_TextureFX.sdsl` | G1, G9 | New. The own file of Liquish. A fractal value noise, warped twice by two more fractal noises, colors three colors and a shade. The noise hashes the integer cell corners of `CMiXNoiseHash`. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXCheckerboard_TextureFX.sdsl` | G1, G4 | New. The own file of Checkerboard. Cells of Size by `Size * RowHeight` composition texels, with a cell corner at the composition center, in two colors. The soft edge is the exact box blur of Softness texels, with no `fwidth` | 0 | Yes |
| `Filters/CMiXLEDPanel_TextureFX.sdsl` | G4, G5 | New. The own file of LEDPanel. Cells of Size composition texels, each of three sub pixel columns, with a grid in composition texels from a texel corner next to the composition center, so it continues across the seam of two tiles. Each sub pixel reads the input once, at the texel center of the middle of its lit area, and a mask darkens its border. Size 1 gives the exact input | `0.5 * Size + 1` on each axis, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Sources/CMiXGradientMesh_TextureFX.sdsl` | G1, G9 | New. The own file of Gradient_Mesh. Four corner colors, mixed across the composition and turned by the gradient noise of `CMiXNoiseHash`, then bent by two sine waves. The position is the composition position, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. The noise is smooth, so a float position that differs by a bit gives the same color |
| `Sources/CMiXWhiteNoise_TextureFX.sdsl` | G1, G9 | New. The own file of MyNoise. One value per grain of Size composition texels from the integer hash of the grain and of the whole unit of Time, faded to the value of the next unit, between two colors. Time is the shared pin, never a local clock | 0 | Yes. At Size 1 with no Transform, the grain is the integer composition texel, so it is exact. A larger Size or a Transform: a grain edge can move by one pixel between two machines, as a cell edge of Noise |
| `Filters/CMiXPhotoFilm_TextureFX.sdsl` | G2 | New. The own file of PhotoFilm. The Rec.709 luma of the encoded color takes a tint from ColorA in the dark tones to ColorB in the light tones and to white at the top, then the color of the input comes back through a gain and a curve, and a gamma bends the result, all on the encoded color. The defaults give the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXSiftHSV_TextureFX.sdsl` | G2 | New. The own file of SiftHSV. A soft match of the encoded hue, saturation and value to Key Color. The matching pixels and the other pixels each take a color or a texture on Input 2 and Input 3, by Match Amount and Other Amount. The amounts 0 give the exact input | 0, plus the Transform reach | Yes. Match Texture and Other Texture in Tile space must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Filters/CMiXBackgroundSubtraction_TextureFX.sdsl` | G2 | New. The own file of BackgroundSubtraction. The distance of the encoded color to the encoded Background on Input 2 gives a matte in the alpha, as Keying. Nothing on Input 2 gives the exact input | 0, plus the Transform reach | Yes. Background in Tile space must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Filters/CMiXColorWaveShaper_TextureFX.sdsl` | G2 | New. The own file of ColorWaveShaper. Each encoded channel goes through a curve: Linear, Inverse, Triangle, Sine, Square or Sawtooth, with a Frequency and a Phase per channel. The defaults give the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXLomograph_TextureFX.sdsl` | G2, G4 | New. The own file of Lomograph. A color shift, a vignette, a contrast and a level curve run Iterations times on the encoded color, then a film curve per channel by Kind. The vignette reads the distance to the composition center in composition widths. The defaults give the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXColorEncoderLUTZ_TextureFX.sdsl` | G2 | New. The own file of ColorEncoder_LUTZ. The encoded color is the index into the 3D lookup table on Input 2, a strip of Size slices, with two reads and a lerp along blue. Nothing on Input 2 gives the exact input | 0, plus the Transform reach | Yes. The table is the same texture on every machine, not a tile. Transform rotation and scale are single machine |
| `Filters/CMiXScanline_TextureFX.sdsl` | G2, G4 | New. The own file of Scanline. The positive half of the product of a cosine along x and a cosine along y, Frequency lines per composition height, with a shift per color channel, multiplies the linear color by Amount. Amount 0 gives the exact input | 0, plus the Transform reach | Yes. The lines read the composition position, so they continue across the seam of two tiles. Transform rotation and scale are single machine |
| `Filters/CMiXHatchFromTexture_TextureFX.sdsl` | G2, G4 | New. The own file of Hatch_FromTexture. The encoded luma times Brightness picks the strokes of the hatch texture on Input 2, a pattern that repeats every Size composition texels from the composition origin, and the paper takes Color, by Amount. Amount 0 or nothing on Input 2 gives the exact input | 0, plus the Transform reach | Yes. The hatch is the same texture on every machine, not a tile, and it repeats on the composition position. Transform rotation and scale are single machine |
| `Filters/CMiXToneMappingDrago_TextureFX.sdsl` | G2, G7 (the Average Luminance is a pin, a global statistic the patch supplies) | New. The own file of ToneMapping_Logarithmic_Drago. The logarithmic curve of Drago with Bias on the luminance of the linear color, as ToneMapping. Amount 0 gives the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXToneMappingFilmicU2_TextureFX.sdsl` | G2, G7 (the Average Luminance is a pin, a global statistic the patch supplies) | New. The own file of ToneMapping_Filmic_U2. The filmic curve of Uncharted 2 by John Hable on each channel of the linear color, divided by the curve at Linear White, as ToneMappingChannel. Amount 0 gives the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXMapColor2D_TextureFX.sdsl` | G2 | New. The own file of the 2D lookups of MapColor; its 1D modes are presets of GradientMap. Two values of the encoded color give a place between Start and End on the 2D map on Input 2, at a mip level from Soften. Nothing on Input 2 gives the exact input | 0, plus the Transform reach | Yes. The map is the same texture on every machine, not a tile. Transform rotation and scale are single machine |
| `Filters/CMiXConvertColorSpace_TextureFX.sdsl` | G2 | New. The own file of ConvertColorSpace. Mode Decode or Encode, with the exact sRGB curve or a Gamma, on the RGB of the input. The defaults, Curve Gamma and Gamma 1, give the exact input | 0, plus the Transform reach | Yes. Transform rotation and scale are single machine |
| `Filters/CMiXLego_TextureFX.sdsl` | G4, G5, G9 (the hue jitter hashes the integer brick index) | New. The own file of Lego. Square bricks of Size composition texels, with a grid from a texel corner next to the composition center, so it continues across the seam of two tiles. Each brick reads the input once, at the texel center of its center, quantizes and turns the hue on the encoded color, and a lit stud and a dark border multiply the linear color. The defaults, Size 1, Levels 256 and HueJitter 0, give the exact input | `0.5 * Size + 1` on each axis, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes. The hue jitter hashes the integer brick index, so it is the same on every machine. Transform rotation and scale are single machine |
| `Filters/CMiXCRT_TextureFX.sdsl` | G4, G5 bounded | New. The own file of CRT. Emulated pixels of Size composition texels, with a grid from a texel corner next to the composition center. Each pixel reads 11 taps at the texel centers of the emulated pixels: five on its line and three on each neighbour line, with Gaussian weights along x and y, so the gaps between the scan lines are dark. A shadow mask in composition texels multiplies the linear color. Warp curves the screen. The defaults, Size 1, MaskDark 1, MaskLight 1 and Warp 0, give the exact input | `2.5 * Size + 1` on x and `1.5 * Size + 1` on y, plus Warp `0.5 * abs(Warp.x) * R.x` on x and `0.5 * abs(Warp.y) * R.y` on y, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes. The mask reads the integer composition texel, so it continues across the seam of two tiles. Transform rotation and scale are single machine |
| `Filters/CMiXMirror_TextureFX.sdsl` | G5 unbounded | New. The own file of Mirror. A line through Center, in composition heights, at Angle. A pixel on the other side reads its mirror image across the line, one read. Amount 0 gives the exact input | the distance of the pixel to the line, up to the whole composition | Single machine: the mirror image reads across the composition |
| `Filters/CMiXKaleidoscope_TextureFX.sdsl` | G5 unbounded, the map on Input 2 reads the same tile or a whole picture | New. The own file of Kaleidoscope. The position around Center, in composition heights, folds into Count mirrored pairs of wedges, then Iterations folds mirror it back into the wedge, and the result reads the input at CellOffset, one read. Past the edge of the input the Tile Sampler pin decides: Linear Clamp stretches the edge, Mirror or Wrap repeats the input, on one machine. The map changes the turn, the zoom and the offset per pixel. Amount 0 gives the exact input | the whole composition | Single machine: the fold reads across the composition |
| `Filters/CMiXDroste_TextureFX.sdsl` | G5 unbounded | New. The own file of Droste. The log polar position around Center, in composition heights, turns into a spiral, and the input repeats inside itself, Scale times smaller each copy, one read. Past the edge of the input the Tile Sampler pin decides: Linear Clamp stretches the edge, Mirror or Wrap repeats the input, on one machine. Amount 0 gives the exact input | the whole composition | Single machine: the spiral reads across the composition |
| `Filters/CMiXTunnels_TextureFX.sdsl` | G5 unbounded | New. The own file of Tunnels. Kind Square, Cylinder or Fly maps the position around Center, in composition heights, to a place along and around a tunnel, one read, with a fog toward the far end. Along and around the tunnel the Tile Sampler pin decides: Linear Clamp stretches the edge of the input, Wrap repeats it, on one machine. Amount 0 gives the exact input | the whole composition | Single machine: the tunnel reads across the composition |
| `Filters/CMiXUndistortOpenCV_TextureFX.sdsl` | G5 bounded | New. The own file of Undistort_OpenCV. The camera model of OpenCV in composition texels: the position goes into the normalized camera plane with FocalLength and OpticalCenter, takes the radial and the tangential distortion, and comes back, one read. The coefficients 0 give the exact input | the largest distance between a pixel and its read position, in composition texels: it follows from the calibration. Plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes, while the reach is inside the pad. Transform rotation and scale are single machine |
| `Filters/CMiXCartesianToPolar_TextureFX.sdsl` | G5 unbounded | New. The own file of CartesianToPolar. The angle around Center, in composition heights, reads x of the input and the distance reads y, with Squeeze, Zoom, Lens and Twirl on the distance, one read. The input repeats in the position math, so the read clamps. Amount 0 gives the exact input | the whole composition | Single machine: the polar read reads across the composition |
| `Filters/CMiXPolarToCartesian_TextureFX.sdsl` | G5 unbounded | New. The own file of PolarToCartesian, the unwrap. The angle around Center, in composition heights, reads x of the output and the distance reads y, one read. The read clamps to the edge of the input: the repeat sampler of the old node is gone. Amount 0 gives the exact input | the whole composition | Single machine: the polar read reads across the composition |
| `Filters/CMiXTransformColorChannel_TextureFX.sdsl` | G5 bounded | New. The own file of TransformColorChannel. Four reads, each at a position that its own matrix moves around the composition center, as the Transform of the base: the three components of Space and the alpha, or the black in CMYK. HSV, HSL and CMYK work on the encoded color. The identity matrices give the exact input | the largest translation of the four matrices times R, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes, while the reach is inside the pad. A rotation or a scale in a matrix is single machine, as the Transform rotation and scale |
| `Filters/CMiXAnaglyph_TextureFX.sdsl` | G5 bounded, Mip | New. The own file of Anaglyph. The depth is a value of the input itself at the mip level Mip. Red reads at the offset `-Shift * (depth - Neutral)` along x, green and blue at the opposite offset, in composition heights: three reads. Shift 0 gives the exact input | `abs(Shift) * max(Neutral, 1 - Neutral) * R.y`, plus `2 ^ Mip`, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes, while the reach is inside the pad, and exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Filters/CMiXMuffy_TextureFX.sdsl` | G5 bounded | New. The own file of Muffy. The read moves along x by a sine of x and along y by a sine of y, in composition heights from the composition center, one read. Past the edge of the input the Tile Sampler pin decides: Linear Clamp stretches the edge, Mirror or Wrap repeats the input, on one machine. Amount 0 gives the exact input | `abs(Amount) * R.y`, plus 1 texel for BSpline and CatmullRom, plus the Transform reach | Yes, while the reach is inside the pad. Transform rotation and scale are single machine |
| `Filters/CMiXBlurGlow_TextureFX.sdsl` | G3, Mip | New. The own file of BlurGlow. The weighted sum of the mip levels 1 to Mip at the pixel, one read per level, at most 14. Brightness multiplies the light of the glow. Amount 0 gives the exact input. Mip is a level, not a fraction of the size, so every machine reads the same levels | `2 ^ Mip`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXCartoon_TextureFX.sdsl` | G3 | New. The own file of Cartoon. Samples taps on a circle of Radius composition texels give the brightest value; the value of the pixel is divided by it, the saturation goes up and the value goes through shade steps, on the encoded color. Samples reads, 16 at the default. Amount 0 gives the exact input | `Radius`, plus the Transform reach | Yes, while the reach is inside the pad. Transform rotation and scale are single machine |
| `Filters/CMiXDropShadow_TextureFX.sdsl` | G3, G5 bounded, Mip | New. The own file of DropShadow. The alpha of the input, moved by Offset along Angle and blurred on a disk of Samples taps of Radius composition texels through `CMiXKernelReduce` at one mip level, gives the cover of the shadow. The input goes over the shadow with a straight alpha. Samples reads, 16 at the default. Opacity 0 gives the exact input. The old node is one pass of 9 taps; a longer blur is more Samples, or a Blur node on the alpha before this node | `Offset * R.y + Radius + 2 ^ Mip`, plus the Transform reach | Yes, while the reach is inside the pad, and exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXEmboss_TextureFX.sdsl` | G3, Mip, the HeightMap on Input 2 reads the same tile or a whole picture | New. The own file of Emboss. Four height taps at Radius composition texels on both axes, at one mip level, give the slope; its light along Direction is a level added to the encoded color of the input or to a mid grey. The height comes from Input 2, or from the input itself when Input 2 is not connected. Five reads. With Colored 1, Amount 0 gives the exact input | `Radius + 2 ^ Mip` on each axis, plus the Transform reach | Yes, while the reach is inside the pad, and exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Filters/CMiXMetallica_TextureFX.sdsl` | G3, Mip | New. The own file of Metallica. On each mip level i from 0 to Mip, four taps `2 ^ (i - 1)` composition texels away give the slope of the brightest encoded channel; the weighted slope lights ColorA and ColorB along two axes. Four reads per level, 24 at the default, 56 at most. Amount 0 gives the exact input. The levels are mip levels, not a fraction of the size, so every machine reads the same levels | `1.5 * 2 ^ Mip`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXRemoveGrain_TextureFX.sdsl` | G3, Mip | New. The own file of RemoveGrain. The change of the color length to the next composition texel on x and on y, on the mip levels 2 to 5, finds the edges; a flat area reads the input at the level Mip, an edge at the level EdgeMip. Two taps per level replace `fwidth`. 13 reads. With Mip 0 and EdgeMip 0, the node gives the exact input. The levels are mip levels, not a fraction of the size, so every machine reads the same levels | `max(32, 2 ^ Mip, 2 ^ EdgeMip) + 1`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `max(32, 2 ^ Mip, 2 ^ EdgeMip)`: the edge test reads the level 5 (the mip alignment test). Above Lmax a seam shows: finding B7 of the shader audit. Transform rotation and scale are single machine |
| `Filters/CMiXFrost_TextureFX.sdsl` | G3, G9 (a hash of the composition texel), the NoiseMap on Input 2 is a whole picture | New. The own file of Frost. A random number per pixel picks a point on the path through the 3 by 3 taps at Radius composition texels, row by row; the two taps next to that point are lerped. The number comes from the map on Input 2, or from a hash of the integer composition texel when Input 2 is not connected. Two reads, three with the map. Radius 0 gives the exact input | `abs(Radius)` on each axis, plus the Transform reach | Yes. The hash takes the integer composition texel, so it is the same on every machine. Transform rotation and scale are single machine |
| `Filters/CMiXKuwaharaSquare_TextureFX.sdsl` | G3, Mip | New. The own file of the square Kuwahara; the sector form is `CMiXKuwahara`. Four square boxes of Radius composition texels toward the four corners share the row and the column of the pixel; each has Samples by Samples taps at one mip level, and the box with the lowest variance gives its mean. The node reads `4 * Samples ^ 2` taps: 100 at the default, 1024 at most. The alpha is reduced with the color | `1.42 * Radius + 2 ^ Mip`, plus the Transform reach | Yes, exact up to Lmax when the tile origins are multiples of `2 ^ Mip`: the mip chain belongs to the tile (the mip alignment test). Transform rotation and scale are single machine |
| `Filters/CMiXBarrelBlurChroma_TextureFX.sdsl` | G5 bounded | New. The own file of BarrelBlurChroma. Samples taps along a barrel distortion around the composition center, in composition heights, from no distortion to the full Distort; each tap has a spectral weight per channel, red at the start, green in the middle, blue at the end. Samples reads, 12 at the default. Distort 0 gives the exact input | `abs(Distort) * D ^ 3 / R.y ^ 2`, with D the distance of the pixel to the composition center in composition texels, plus the Transform reach | Yes, while the reach is inside the pad. The reach grows toward the corners of the composition. Transform rotation and scale are single machine |
| `Filters/CMiXBlurNoise_TextureFX.sdsl` | G5 bounded, G9 (Time and a value noise) | New. The own file of Blur_Noise. Samples taps follow the flow of a value noise field in composition heights for Length composition heights; each tap is tinted by its direction. The same path from the next composition texel on x and on y gives the relief in place of `ddx` and `ddy`. A shade by the flow at the end of the path and a vignette of the composition follow. `3 * Samples` reads, 96 at the default. Amount 0 gives the exact input | `abs(Length) * R.y + 1`, plus the Transform reach | Yes, while the reach is inside the pad. The noise takes a float position, so a pixel on a cell edge can differ by one pixel: the documented limit of G9. Transform rotation and scale are single machine |
| `Sources/CMiXVoronoise_TextureFX.sdsl` | G1, G9 | New. The own file of Voronoise. Each cell has a point and a value from the integer hash of the cell and Seed, as in `CMiXVoronoi`. The value of a pixel is the mean of the values of the 5 by 5 cells around it, weighted by the distance to their points: Blur 0 gives flat cells, Blur 1 a smooth noise. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXPlasma_TextureFX.sdsl` | G1, G9 | New. The own file of Plasma. The position in composition heights from the composition center goes through three sine warps and three ring steps, then a sine of the rings per channel; the luma of the three channels lerps two colors. The position is the composition position, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. The plasma is smooth, so a float position that differs by a bit gives the same color |
| `Sources/CMiXQuasiCrystal_TextureFX.sdsl` | G1, G9 | New. The own file of QuasiCrystal. The sum of Waves plane waves at equal angles, Scale crests per composition height, around the composition center, folded into 0 to 1 by a triangle wave, lerps two colors. The position is the composition position, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. The waves are smooth, so a float position that differs by a bit gives the same color, except on the fold where the value is 0 or 1 |
| `Sources/CMiXNeurons_TextureFX.sdsl` | G1, G9 | New. The own file of Neurons. A ray from the view through the pixel, with the composition center on the axis of the view, takes Iterations steps through a field of sine and cosine strands that turn along the ray; the luma of a shade of the end point lerps two colors. The view is the composition, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. The ray starts from the float composition position, so a pixel on the edge of a strand can differ between two machines |
| `Sources/CMiXMandelbrot_TextureFX.sdsl` | G1 | New. The own file of AddonMandelbrot. The composition shows the complex plane around Center, with the composition aspect, zoomed by Zoom. z goes to `z * z + c` for Iterations steps, at most 2000, until it leaves the circle of radius 2; c is the position for the Mandelbrot set and Control for the Julia set, Morph lerps them. The mean of `1 - smoothstep(0, 2, abs(z))` over the steps lerps two colors. The position is the composition position, so a sub rectangle equals the crop of the whole composition | 0 | Yes. Near the edge of the set, a float position that differs by a bit can give another value |
| `Sources/CMiXElectricity_TextureFX.sdsl` | G1, G9 | New. The own file of AddonElectricity. A flash along the horizontal center line moves up and down by a value noise of x and Time from `CMiXNoiseHash`, in place of the noise volume of the old node; a second flash along a diagonal widens the glow. The glow and an ambient glow mix the two colors in linear light, and a glow above 1 adds more light. The position is in parts of the composition, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge of the noise can move the flash by one pixel between two machines: the position of a cell is the floor of a float |
| `Filters/CMiXGrain_TextureFX.sdsl` | G2, G9 (a hash of the grain and of Time) | New. The own file of Grain. A film grain: one value per grain of Size composition texels from the integer hash of the grain, the whole unit of Time and Seed, one per channel or one for the three channels by GreyScale, added to the encoded color by Amount. The old file returned a random pattern of four channels, warped by a read of the input at another place; its unused code meant a random threshold of the input. The read at another place and the random alpha are gone. Amount 0 gives the exact input | 0, plus the Transform reach | Yes. At Size 1 with no Transform, the grain is the integer composition texel, so it is exact. A larger Size or a Transform: a grain edge can move by one pixel between two machines. Transform rotation and scale are single machine |
| `Sources/CMiXSolidColor_TextureFX.sdsl` | G1 | New. The own file of AddonColor. Every pixel takes Color, its alpha too | 0 | Yes |
| `Sources/CMiXTexCoord_TextureFX.sdsl` | G1 | New. The own file of TexCoord. Red and green hold x and y of the composition position after Transform, 0 to 1, y down; blue is 0 and alpha 1. The output is data, not a color, in a 32 bit float texture. The position is the composition position, so a sub rectangle equals the crop of the whole composition | 0 | Yes. The value is the float composition position of the pixel center, so two machines can differ by a bit |
| `Sources/CMiXLava_TextureFX.sdsl` | G1, G9 | New. The own file of Lava. The sum of Octaves octaves of the absolute value of a gradient noise, between two colors. The noise is the classic noise of the old node, with its gradients near an octahedron, its scale `2.2` and the gradient scale `1.79 - 4.27 * Phi * g . g` that Phi changes; the integer hash of the cell corners of `CMiXNoiseHash` replaces its permutation polynomial. The position is the composition position in cells, so a sub rectangle equals the crop of the whole composition. Time is the shared pin, never a local clock | 0 | Yes. A cell edge can move by one pixel between two machines: the position of a cell is the floor of a float |
| `Sources/CMiXPillow_TextureFX.sdsl` | G1 | New. The own file of Pillow. The product of two one axis smoothsteps of the distance to the composition edges, each with a flat middle of Size and a curve of Falloff, mixes two colors in linear light. The position is in parts of the composition, so a sub rectangle equals the crop of the whole composition | 0 | Yes. The shape is smooth, so a float position that differs by a bit gives the same color |
| `Mixer/CMiXColorDistance_TextureFX.sdsl` | G8 | New. The own file of ColorDistance. The edge of Wipe travels over the Oklab distance of A and B with Softness and Invert, so the pixels where A and B are alike change to B first, and a fade by `Fader ^ FadePower` covers the rest. The alpha is mixed with the color. Fader 0 gives the exact input A, Fader 1 gives B | 0, plus the Transform reach | Yes. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXWaveWipe_TextureFX.sdsl` | G8, G5 | New. The own file of the mixer Wave; the name `CMiXWave` belongs to the warp. A sine wave across Angle moves the read along Angle. A takes the move with the weight Fader, B with the weight Fader - 1; the weight scales the move and the number of waves. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Amplitude) * R.y`, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXCircleStretch_TextureFX.sdsl` | G8, G5 unbounded | New. The own file of Circle_Stretch. A circle grows from Center until it covers the farthest corner, with the edge of Wipe Circle, Softness and Invert. Each pixel reads along the ray from Center through it: the disk squeezes the whole ray of B, the ring outside squeezes the whole ray of A. The mask lerps A and B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | the pad: a read moves along the ray from Center up to the edge of the composition | Single machine. A tile reads the ray across the composition |
| `Mixer/CMiXSlide_TextureFX.sdsl` | G8, G5 unbounded | New. The own file of Slide. A moves along Angle by Fader times the width of the composition along Angle, and B follows it one width behind. The seam is the edge of Wipe Linear, with Softness and Invert. The mask lerps A and B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | the pad: a read moves up to the width of the composition | Single machine. A tile reads the part of the composition that moves onto it |
| `Mixer/CMiXMorph_TextureFX.sdsl` | G8, G5 | New. The own file of Morph. The mean luma of A and B on the encoded color, from -1 to 1, times Strength moves the read along Angle. A takes the move with the weight Fader, B with the weight Fader - 1. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Strength) * R.y`, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXBlood_TextureFX.sdsl` | G8, G5 unbounded, G9 | New. The own file of Blood. Slide, with a progress per column of `min(Fader * (1 + Drip * n), 1)`, n a value noise across the move from `CMiXNoiseHash`, so some columns lead and the change drips. The mask lerps A and B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | the pad: a read moves up to the width of the composition | Single machine. A tile reads the part of the composition that moves onto it. The noise reads the composition position, so it is the same on every machine |
| `Mixer/CMiXDispersionBlur_TextureFX.sdsl` | G8, G5 | New. The own file of Dispersion_Blur. A disk blur of Samples taps on the golden angle spiral, in linear light: A with the radius `Fader * Radius`, B with `(1 - Fader) * Radius`, in composition heights. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Radius) * R.y`, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXAngularFlow_TextureFX.sdsl` | G8, G4, G5 | New. The own file of AngularFlow, a filter with two inputs that is now a mixer. The composition is cut into square cells of Size composition texels, centered on the composition center. The map on Input 3 is read once per cell, at its center; the sign of its red and its green gives a diagonal step of Amount, and Direction adds a move. A stays in place, B reads at the move times 1 - Fader. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | B: `(1.42 * abs(Amount) + length(Direction)) * R.y`. The map: `0.71 * Size`. Plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` and the map must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXVerticalFlow_TextureFX.sdsl` | G8, G5 | New. The own file of VerticalFlow, a filter with two inputs that is now a mixer. The value of A by Read, on the encoded color, times Amount moves the read of B along Angle. A stays in place, B reads at the move times 1 - Fader. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Amount) * v * R.y`, v the largest value of the Read (1, or 1.73 for Length, more for a value above 1), plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXDisplaceEcho_TextureFX.sdsl` | G8, G5 | New. The own file of Displace_Echo, the Echo of the shader audit (B2), a filter with three inputs that is now a mixer. Input B is the last frame: the engine feeds the output of the node back. The map on Input 3 holds a composition position in red and green, as the output of TexCoord, read as data at the texel center. A stays in place, B reads at `lerp(pixel, map position, Speed * (1 - Fader))`. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `abs(Speed) * D`, D the largest distance in composition texels from a pixel to its map position, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` and the map must be the same tile as `Texture0`, and the map holds composition positions, not tile positions. Transform rotation and scale are single machine |
| `Mixer/CMiXWaveScrawler_TextureFX.sdsl` | G8, G5 | New. The own file of Wave_Scrawler. The butterfly curve of Temple Fay at the angle from Center times Waves, times Amplitude, moves the read along Angle. A takes the move with the weight Fader, its red at `1 - Chromatic` and its blue at `1 + Chromatic` times the move; B takes the move with the weight 1 - Fader. A and B mix by Fader, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | `5.72 * abs(Amplitude) * (1 + abs(Chromatic)) * R.y`, plus 1 texel for BSpline and CatmullRom on A and B, plus the Transform reach | Yes, while the reach is inside the pad. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |
| `Mixer/CMiXThresholdDiscard_TextureFX.sdsl` | G8 | New. The own file of ThresholdDiscard, a filter with two inputs that is now a mixer. The edge of Wipe travels over the Oklab distance of A to Key Color, from 0 to Range, with Softness and Invert: `Fader * Range` is the threshold, and B shows where A is near the key. The mask lerps A and B, the alpha too. Fader 0 gives the exact input A, Fader 1 gives B | 0, plus the Transform reach | Yes. `Texture1` must be the same tile as `Texture0`. Transform rotation and scale are single machine |

`Texturize_CMiX` samples `Texture0` near the tile origin for every pixel. A later conversion is possible: a grid in composition space and the aspect from `CompositionResolution`.

## Uber presets

A preset is a row of pin values. The pins that a row does not name keep their defaults: Cycles 1, Phase 0, Compute Alpha on.
The alpha of the result is the alpha of the strip. A key preset puts its matte in the alpha of the strip.

### Threshold

| Preset | Read | Low | High | Softness | Blur | Invert | Ramp | Blend Mode | Mix | What the preset corrects |
|---|---|---|---|---|---|---|---|---|---|---|
| Threshold | Luma | 0.5 | 2 | 0.02 | 0 | 0 | black to white | Normal | (1, 1, 1, 1) | Reads the luma, not only the red channel. No `fwidth` antialiasing, so the tiles need no 2^L alignment. Softness 0.02 is the old Smooth, with a smoothstep edge in place of the linear ramp. The alpha is the strip alpha times the input alpha: the old alpha was 1 |
| Pulse | Red | 0.5 | 1.5 | 1 | 0 | 0 | black to white | Normal | (1, 1, 1, 1) | The band stays from 0 to 1. The old notch was negative inside the plateau and 0 outside, also when inverted. Center, SlopeWidth, CenterWidth and ChannelType of the old node have no pin |
| Pulse_Amber | Luma | 0.4 | 0.6 | 0.02 | 0 | 0 | `#101830` to `#FFB000` | Normal | (1, 1, 1, 1) | New. An amber band on dark blue, from the luma |
| Shadows | Luma | -1 | 0.33 | 0.15 | 0 | 0 | black to white | Multiply | (1, 1, 1, 1) | A smoothstep band on encoded luma replaces the pow 4 luma weight. The curve differs. The saturation push of the old iLerp is gone. The alpha is the strip alpha times the input alpha |
| Midtones | Luma | 0.33 | 0.66 | 0.15 | 0 | 0 | black to white | Multiply | (1, 1, 1, 1) | As Shadows |
| Highlights | Luma | 0.66 | 2 | 0.15 | 0 | 0 | black to white | Multiply | (1, 1, 1, 1) | As Shadows |
| Keying_Luma | Luma | 0.42 | 2 | 0.16 | 0 | 0 | black to white | Normal | (1, 1, 1, 1) | Writes RGBA, a mask. A smoothstep replaces the linear ramp. Rec.709 luma on encoded values replaces Rec.601. The edge runs from encoded luma 0.26 to 0.42, the old linear luma 0.055 to 0.15 |
| Keying_Channel | The Type of the old node, Alpha by default | 0.4 | 2 | 0.2 | `AlphaBlur * log2(max R)` of the old node | 0 | (1, 1, 1, 0) to (1, 1, 1, 1) | Normal | (0, 0, 0, 1) | The matte is in the alpha of the strip, and Mix changes only the alpha. No sqrt premultiply. Blur is a mip level in place of a fraction of the mip chain. SourceAlpha of the old node has no pin |

### GradientMap

A value above High gives the last color of the strip, and a value below Low gives the first color.

| Preset | Read | Low | High | Blur | Ramp | Cycles | Phase | Soften | Blend Mode | Mix | What the preset corrects |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GradientMap | Luma | 0 | 1 | 0 | ColorA to ColorB | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | Rec.709 luma on encoded values replaces the luma on linear values, and a luma above 1 gives ColorB in place of an extrapolated color |
| Wave_Display | Luma | 0 | 1 | 0 | Background color to Wave color | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The alpha is the strip alpha times the input alpha in place of the alpha of the Wave color. The read runs on encoded values |
| Colorama | Luma | 0 | 1 | 0 | the strip baked from the Colors and Positions buffers of the old node | 1 | the Phase of the old node | 0 | Normal | (1, 1, 1, 1) | One read of the strip replaces the loop over the buffers, and a luma outside the stops gives the edge color in place of transparent black. The read runs on encoded values |
| Colorize | Length | 0 | 1 | 0 | A at 0, B at 0.5, C at 1 | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The alpha is the strip alpha times the input alpha in place of 1, and the read uses a clamp sampler in place of a wrapping sampler. The read runs on encoded values |
| TriColor | Luma | 0 | 1 | 0 | A at 0, B at the Center value of the old node, C at 1 | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The strip is linear between the stops in place of the Smooth curve, which the old node gives only at Center 0.5 and Smooth 0.5. The read runs on encoded values. SingleChannel and ClampColor of the old node have no pin |
| MapColor Luma | Luma | `-Start / End` of the old node | `(1 - Start) / End` of the old node | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | Rec.709 luma on encoded values replaces the weights 0.33, 0.59 and 0.11 on linear values, which add up to 1.03 |
| MapColor Red | Red | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The red channel gives the whole strip color in place of the red channel of the strip in the old RGBA mode. The read runs on encoded values |
| MapColor Green | Green | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | As MapColor Red, for the green channel. The read runs on encoded values |
| MapColor Blue | Blue | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | As MapColor Red, for the blue channel. The read runs on encoded values |
| MapColor Alpha | Alpha | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | As MapColor Red, for the alpha channel |
| MapColor Hue | Hue | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The hue of the encoded color replaces the hue of the linear color, and Soften is a mip level of the strip in place of a level from the size of the view |
| MapColor Saturation | Saturation | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The HSV saturation of the encoded color replaces the HSL saturation of the linear color |
| MapColor Value | Value | 0 | 1 | 0 | the strip on Input 2 of the old node | 1 | 0 | 0 | Normal | (1, 1, 1, 1) | The value of the encoded color replaces the value of the linear color, so mid grey gives the middle of the strip |

### SetAlpha

When nothing is connected to Alpha From, the new alpha is the alpha of the input, so the default pins give the input back.
The patch must check this: a default texture that the node binds has a size, and then the shader reads it in place of the input alpha.

| Preset | Alpha From Space | Read | Invert | Opacity | Alpha Blend | Premultiply | Blend Mode | Mix | What the preset corrects |
|---|---|---|---|---|---|---|---|---|---|
| SetAlpha | Tile, a mask on Input 2 | The Alpha Channel of the old node, Red by default. Value for Lightness | 0 | 1 | Normal | 0 | Normal | (1, 1, 1, 1) | The read runs on encoded values in place of linear values. The old Lightness was the max of the channels, which is Value. Invert is 0 in place of the old default true. The old node multiplied the alpha: Alpha Blend Multiply gives the old look, Normal replaces the alpha |
| UnPremultiply | Tile, nothing on Input 2 | Alpha | 0 | 1 | Normal | -0.5 | Normal | (1, 1, 1, 1) | A pixel with alpha 0 keeps its color, so it gives no division by zero. The old Power 0.5 divided by the square root of the alpha: Premultiply -0.5 gives it |
| Premultiply | Tile, nothing on Input 2 | Alpha | 0 | 1 | Normal | 1 | Normal | (1, 1, 1, 1) | The color is multiplied by the final alpha only when the user asks, so the layer composite gets straight alpha by default |

### Keying

The distance to Key Color is measured in Oklab. The distances from Low to High are removed, as the band of Threshold,
and Softness grows the edge outward on both sides. The matte goes into the alpha. The color stays straight. The Oklab
distance is about 0.6 times the YUV distance of the old node.

| Preset | Key Color | Luma Weight | Low | High | Softness | Invert | Despill | Blend Mode | Mix | What the preset corrects |
|---|---|---|---|---|---|---|---|---|---|---|
| Keying_Chroma | (0.05, 0.64, 0.14, 1), the linear value of the old ChromaKey (0.25, 0.82, 0.41) | 0 | 0 | 0.003 | 0.057 | 0 | 0 | Normal | (1, 1, 1, 1) | Writes the input color with the matte in the alpha in place of a one channel mask, and a smoothstep edge in an Oklab distance replaces the linear ramp in a YUV distance. The edge runs from the Oklab distance 0.003 to 0.06, the old YUV distance 0.005 to 0.1 |
| Keying_Chroma_Blue | (0.16, 0.31, 0.71, 1) | 0 | 0 | 0.003 | 0.057 | 0 | 0 | Normal | (1, 1, 1, 1) | As Keying_Chroma, for a blue screen |
| Keep_Color | (0, 1, 0, 1) | 0 | 0 | 0.2 | 0.05 | 1 | 0 | Normal | (1, 1, 1, 1) | New. Invert keeps the pixels near the key color and removes the rest |

### ColorGrading

The chain has a fixed order: Exposure on linear values, then on encoded values Levels, Lift and Gain, Gamma, Contrast,
Saturation and Vibrance, Hue, Invert and Clip. Each pin is neutral at its default. Lift, Gamma, Gain and Vibrance are
colors, and grey is neutral. A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is
Normal and Mix is (1, 1, 1, 1). The alpha of the input passes through. In the rows, s is the Strength and C is the
Color of the old node.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Vibrance | Vibrance ((the VibranceRGB of the old node) + 1) / 2 per channel: the old default (1, 1, 1) is white | The vibrance runs on encoded values around the Rec.709 luma in place of linear values. Grey is neutral, and the alpha passes through |
| Clamp | Clip 1 | The same result as the old node at Min 0 and Max 1, and the alpha passes through. Other Min and Max values have no pin: Out Low and Out High remap, they do not clamp |
| ColorGrading | By the Grading Function of the old node. Brightness: Lift s * C + 0.5, Gain (1 + s * C) / 2. Contrast: Contrast (s + 1) * C.r - 1. Saturation: Vibrance grey (s + 1) / 2. Hue: Hue s. Gamma: Gamma (s * C + 1) / 2. Exposure: Exposure s. Gain: Gain (s * C + 1) / 2. Lift: Lift (s * C + 1) / 2 | One node holds every function in place of one function per node. Exposure drops the Color C of the old node. The hue wraps around: the old hue did not wrap. The Adjustment Weight goes: a Threshold file into Mix weights the grade per pixel. The levels run on encoded values and Exposure on linear values. Gain multiplies the encoded value: for the old linear gain, use Exposure log2(s + 1). The old operations changed the alpha, now it passes through |
| HSCB | Hue: the Hue of the old node. Saturation: the Saturation of the old node. Contrast 2 ^ (the Contrast of the old node) - 1. Exposure: the Brightness of the old node | Brightness was a multiply by 2 ^ Brightness, which is Exposure. A linear contrast around Pivot replaces the power contrast on the length of the color vector. Saturation scales the distance from the Rec.709 luma in place of the HSV saturation. HueCycles and the saturation gamma (SaturationBalance) go: Vibrance boosts the dull colors. Exposure runs before the contrast, by the fixed order of the chain |
| Levels | In Low, In High, Out Low and Out High: the grey value of FromBlack, FromWhite, ToBlack and ToWhite. Gamma grey 1 / (2 * the Gamma of the old node). Clip 1 for the Type Both or Top, 0 for None or Bottom | The old exponent was Gamma, so a Gamma above 1 made the image darker. The wheel uses 1 / (2 * Gamma), as Resolve. One level for the three channels replaces the levels per channel, and the alpha stays. The gamma runs after the output range in place of before it, and the clamp is at the end of the chain. A negative value decodes as 0, so None and Bottom give the same result |
| Bias | Gamma grey ln(0.5) / (2 * ln(Amount)) per channel, for an Amount from 0 to 0.7. Amount 0.5 gives grey | A gamma curve replaces the Schlick curve x / ((1 / Amount - 2) * (1 - x) + 1). Both curves map 0.5 to Amount, the shoulders differ. The old default Amount 1 gave white, now grey is neutral. A negative Amount inverted the result: use Invert 1 |
| Invert | Invert 1, or the Factor of the old node | Replaces the RGB mode of Invert_CMiX. The invert runs on the encoded value and decodes after it. The old mode encoded with a 2.2 gamma and wrote the inverted value without a decode, so the result was too light. InvertAlpha has no pin: the alpha passes through |

### Quantize

The steps run on encoded values. Each pin is neutral at its default: Levels 256 with Dither 0 gives the exact input. A
row names only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1).
The alpha of the input passes through.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Quantize | Levels 1 / (the StepSize of the old node) + 1. Bias 0.5 for the Mode Round, 0 for Floor, 1 for Ceil | The steps run on encoded values in place of linear values. One Levels for the three channels replaces the StepSize per channel, and the alpha passes through: QuantizeAlpha has no pin |
| Dither | Levels 2, Dither 1 | The compare runs on the encoded value, and the limit is (index + 0.5) / 64 in place of index / (Threshold * 10), which reached 6.4 and made the image almost black. The 8 by 8 Bayer matrix replaces the old table, which repeated one 4 by 4 quadrant three times. Threshold has no pin: Bias moves the limit. DitherXY has no pin: Offset moves the pattern |
| Dither PS1 | Levels 32, Bias 0, Dither 1 | The 8 by 8 Bayer matrix replaces the 4 by 4 PS1 table, and the top level is 1 in place of 248 / 255. The amplitude is one level, with no division by Threshold |
| Posterize | Levels: the Levels of the old node + 1. Softness: the Smooth of the old node | The steps run on encoded values. One Levels for the three channels replaces the Levels per channel. The old Dithering read the tile UV, not a pixel pattern: Dither replaces it. Phase and the HSV, HSL and CMYK color spaces have no pin |
| NoiseDithering | Levels 256, Dither 1, Dither Noise 1 | The integer hash of the composition texel replaces the sine hash of the tile pixel, so the noise is the same on every machine. One noise value for the three channels replaces one per channel. The grain exponent and the Uniform mode go. Time has no pin: Offset moves the noise. The old output was not quantized |

### ColorMatrix

The matrix runs on the components of Space: the encoded color for RGB, HSV, HSL and CMYK, the linear color for Oklab.
Each row gives one output component from the three components and the alpha, then Offset is added. In CMYK the fourth
component is the black, and the alpha passes through. The default is the exact input: the identity rows, Offset 0, Clip 0.
A row names only the pins that it sets. The other pins keep their defaults, Space is RGB, Blend Mode is Normal and Mix is
(1, 1, 1, 1).

For the Factor f of the old Invert, each -1 of a row becomes 1 - 2f and each 1 of Offset becomes f. For Invert Hue, the
offset is 0.5 f. In HSV, HSL and CMYK, and for Invert Hue, this rule lerps the component by f. InvertAlpha of the old node had no effect: the code dropped its result. Row3 (0, 0, 0, -1) with the
Offset w 1 inverts the alpha in every space except CMYK. A matrix with an offset gives all 16 modes of the old Invert.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ColorMatrix | Space: RGB for the RGBA type of the old node, HSL for HSLA, HSV for HSVA, CMYK for CMYK. Row0 to Row3: Channel0 to Channel3 of the old node. Clip 1 | The matrix runs on encoded values in place of linear values. The default is the identity in place of rows of 1. Clip is on the result color, not on the components, so a hue above 1 turns around in place of a stop at red |
| TransformColor | Row0 to Row3: the columns 0 to 3 of the Transform of the old node. Clip 0 | The old node multiplied the color as a row vector, `mul(color, Transform)`, so a row of this file is a column of the old matrix. The matrix runs on encoded values |
| Invert RGB | Row0 (-1, 0, 0, 0), Row1 (0, -1, 0, 0), Row2 (0, 0, -1, 0), Offset (1, 1, 1, 0) | The invert runs on encoded values, as the Invert pin of ColorGrading |
| Invert Red | Row0 (-1, 0, 0, 0), Offset (1, 0, 0, 0) | As Invert RGB |
| Invert Green | Row1 (0, -1, 0, 0), Offset (0, 1, 0, 0) | As Invert RGB |
| Invert Blue | Row2 (0, 0, -1, 0), Offset (0, 0, 1, 0) | As Invert RGB |
| Invert Red Green | Row0 (-1, 0, 0, 0), Row1 (0, -1, 0, 0), Offset (1, 1, 0, 0) | As Invert RGB |
| Invert Red Blue | Row0 (-1, 0, 0, 0), Row2 (0, 0, -1, 0), Offset (1, 0, 1, 0) | As Invert RGB |
| Invert Green Blue | Row1 (0, -1, 0, 0), Row2 (0, 0, -1, 0), Offset (0, 1, 1, 0) | As Invert RGB |
| Invert Value | Space HSV, Row2 (0, 0, -1, 0), Offset (0, 0, 1, 0) | The value of the encoded color in place of the linear color |
| Invert Lightness | Space HSL, Row2 (0, 0, -1, 0), Offset (0, 0, 1, 0) | The old mode read the hue, the chroma and the value, and wrote them back as hue, saturation and lightness, so the hue and the saturation changed too. Now only the HSL lightness changes |
| Invert Saturation | Space HSL, Row1 (0, -1, 0, 0), Offset (0, 1, 0, 0) | As Invert Lightness: the HSL saturation in place of the chroma. A grey gets saturation 1 and hue 0, so it turns red, as in the old mode |
| Invert Hue | Space HSV, Offset (0.5, 0, 0, 0) | The complementary hue with the same saturation and value. The old mode mirrored the color around its mean, 2 * mean - c, which changed the saturation and the value. The rows (-1/3, 2/3, 2/3, 0), (2/3, -1/3, 2/3, 0), (2/3, 2/3, -1/3, 0) in RGB give that mirror |
| RGB Shift | Row0 (1/3, -2/3, -2/3, 0), Row1 (-2/3, 1/3, -2/3, 0), Row2 (-2/3, -2/3, 1/3, 0), Offset (1, 1, 1, 0) | The same math as the old mode, Invert RGB then Invert Hue, c + 1 - 2 * mean, on encoded values |
| Invert Cyan | Space CMYK, Row0 (-1, 0, 0, 0), Offset (1, 0, 0, 0) | The CMYK of the encoded color, with no clamp of the components to 1e-8 |
| Invert Magenta | Space CMYK, Row1 (0, -1, 0, 0), Offset (0, 1, 0, 0) | As Invert Cyan |
| Invert Yellow | Space CMYK, Row2 (0, 0, -1, 0), Offset (0, 0, 1, 0) | As Invert Cyan |
| Invert Black | Space CMYK, Row3 (0, 0, 0, -1), Offset (0, 0, 0, 1) | As Invert Cyan |

### ConvertColor

The input is read as the components of From, and the output is written as the components of To. RGB is the color.
HSV, HSL and CMYK are the plain components of the encoded color. Oklab is the components of the linear color. The black
of CMYK is in the alpha channel: To CMYK writes it there, From CMYK reads it there and gives an opaque color. The other
conversions keep the alpha. From and To are RGB by default, and the same From and To give the exact input. The
components need a float output texture: an sRGB texture encodes them again.

| Preset | From | To | What the preset corrects |
|---|---|---|---|
| HSVtoRGB | HSV | RGB | The components are of the encoded color, and the result decodes to linear values |
| HSLtoRGB | HSL | RGB | As HSVtoRGB |
| RGBtoHSV | RGB | HSV | The HSV of the encoded color in place of the linear color |
| RGBtoHSL | RGB | HSL | As RGBtoHSV |

No mode of ConvertColorSpace maps to this file. The six modes encode or decode the RGB values with the sRGB curve or a
Gamma, and this file always reads and writes RGB as the linear color. ConvertColorSpace keeps its own file (plan, phase 7).
Its Gamma pin has no pin here: ColorGrading has Gamma.

### ToneMapping

The curve runs on the Rec.709 luminance of the linear color, and the color is scaled by the ratio of the two luminances,
so it keeps its hue. The result is a display value, kept linear. Exposure is in stops and is multiplied by Key Value /
Average Luminance. The old files read the average luminance from Texture1. It is now the pin Average Luminance, a value
that the patch supplies, 1 by default. Amount 0 gives the exact input. A row names only the pins that it sets. The other
pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). The alpha of the input passes through.

The old pins: Auto Exposure 0 is Exposure. Auto Exposure 1 is Key Value with the measured Average Luminance. Bloom
Threshold t is Exposure minus t. Luminance Saturation is Saturation. Max Value is Max Value, 1.25 by default as before.
Auto Exposure 2 (the key 1.03 - 2 / (2 + log10(average + 1))) and Auto Exp React have no pin: the patch computes them
from the measured value.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Reinhard | Curve Reinhard, Amount 1 | The luminance uses the Rec.709 weights of the linear color in place of the Rec.601 weights. The old default Luminance Saturation 0 gave grey: Saturation 1 keeps the color. Reinhard is Reinhard Modified with a high White Level |
| Reinhard_Modified | Curve ReinhardModified, White Level 4, Amount 1 | As Reinhard. The old default White Level 0 divided by zero. At White Level 1 the curve does not change the luminance |
| Exponential | Curve Exponential, Amount 1 | As Reinhard. The old default White Level 0 gave white |
| Logarithmic | Curve Logarithmic, Amount 1 | As Reinhard. The old default White Level 0 divided by zero |

### ToneMappingChannel

The curve runs on each channel of the linear color, so a bright color goes to white. Exposure, Key Value, Average
Luminance and Max Value are the same as in ToneMapping, and the old Texture1 average luminance is the pin Average
Luminance here too. Amount 0 gives the exact input. The alpha of the input passes through.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Linear | Curve Linear, Amount 1 | The exposure and the clamp to Max Value, as the old node. The average luminance is a pin |
| Filmic_ALU | Curve FilmicALU, Amount 1 | The same curve of John Hable. The average luminance is a pin |

### Mosaic

The defaults give a plain pixelate: cells of 32 composition texels, a full square, the cell color with its alpha. Cell Width 1
gives the exact input with Sample Mode Linear or NearestNeighbor. CubicBSpline smooths also at a texel center. The cell
read is at the texel center of the cell center, so nothing moves by a part of a texel. A cell center is at the
composition center. Sides is rounded, below 3 gives a circle. Size By and Size Response set the size of the shape, on the encoded color.
Edge is in composition texels, and the soft edge mixes in linear light. Edge Glow is a second soft edge, centred
on the edge of the shape, as a fraction of the shape size: it grows with the shape, as the edge of the old Halftone 2.
Out of the shape the color is Background, with
its alpha times the alpha of the cell, as the old nodes kept the cell alpha. The shape has the color of the cell: for the fixed colors of an old node, add a GradientMap after the node.
A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is
(1, 1, 1, 1). Cell Height equals Cell Width when the row does not set it. R is `CompositionResolution`.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Tiles | Cell Width: FactorXY.x of the old node. Cell Height: FactorXY.y. Shape Size `max(1, Cell Height / Cell Width)` | The read is the texel at the cell center, not a linear mix a quarter texel off. A cell center, not a cell corner, is at the composition center, so the cells move by half a cell. The old default 0.5 was the exact input: Cell Width 1 gives it |
| Mosaic | Cell Width R.x / Cells.x. Cell Height R.y / Cells.y. Shape Size `max(1, Cell Height / Cell Width)`. Flatten 0. Repeat Cells.x * Scaling.x. Mirror 1 for the Mirror of the old node | One Repeat replaces the Scaling per axis. The repeat does not turn: Rotation has no pin. Stripes has no pin. The old Mirror put a cell edge at the composition center, now a cell center is there |
| OldGlass | Cell Width R.x / (Steps.x + 1). Cell Height R.y / (Steps.y + 1). Shape Size `max(1, Cell Height / Cell Width)`. Flatten (1 - 0.5 ^ BubblePow) * Fade.x | The read moves toward the cell center, not the cell corner. The grid is centered on the composition. One Flatten replaces the Fade per axis |
| Dots | Cell Width: PixelSize.x of the old node. Cell Height `PixelSize.y`. Roundness 1. Shape Size `0.96 * Scale.y`. Size By Max. Size Response 1, or 0 for Point. Background (0, 0, 0, 1), or (0, 0, 0, 0) for Alpha. Shape Stretch `log16(Scale.x / Scale.y)` | The dot keeps the cell color: the old node divided the color by its max, and a black cell gave NaN. Edge replaces the `fwidth` edge, so the tiles need no 2^L alignment |
| Halftone 0 | Cell Width R.y / NumberOfTiles. Roundness 1. Shape Size DotSize * NumberOfTiles. Background (0, 0, 0, 1) | The cells are square in composition texels, so a dot is round on a 16:9 composition. The grid is centered. Brightness has no pin: add a ColorGrading after the node. Background keeps the alpha of the cell, as the old node |
| Halftone 1 | As Halftone 0, with Size By Length, Size Response 1, Shape Size 1.155 * DotSize * NumberOfTiles | The length reads the encoded color. The dot size has no division by the value, so a black cell gives no NaN. Background keeps the alpha of the cell, as the old node |
| Halftone 2 | As Halftone 1, with Edge 0 and Edge Glow: the Softness of the old node (1.35) | The soft edge is clamped from 0 to 1. The old ramp went below 0 and above 1 and divided by the value of a black cell. Edge Glow centers the ramp on the edge of the dot and grows it with the dot, as the old ramp |
| Halftone 3 | Cell Width R.y / NumberOfTiles. Roundness 1. Size By Red. Size Response 1. Shape Size 2 * DotSize * NumberOfTiles. Background (0, 0, 0, 1) | One dot per cell replaces the sum of three neighbour dots, so one read replaces three. The dot has the cell color: a Threshold after the node gives white dots. Background keeps the alpha of the cell, as the old node |
| Halftone 4 | Cell Width R.y / NumberOfTiles. Shape Stretch 1. Shape Angle 0.25. Size By Length. Size Response 1. Shape Size 0.577 * DotSize * NumberOfTiles. Background (0, 0, 0, 1) | The bar is in the middle of the cell, not at its left edge. The bar has the cell color, not white. Shape Stretch 1 makes the bar 16 times wider than high, so it crosses the full height of the cell, as the old bar |
| LumaDots | Cell Width: PixelSize of the old node. Roundness 1. Shape Size 1.2. Size By Luma. Size Response 1. Background: ColorA of the old node | The dot size follows the luma, not four fixed steps that swap the dot and the background. A GradientMap from ColorA to ColorB after the node gives the two colors |
| ThermalPrinter | Cell Width: PixelSize of the old node. Shape Stretch 1. Shape Angle 0.25. Size By Luma. Size Response 1. Edge 0. Background (0, 0, 0, 1) | The width of the bar follows the luma, not a table of six steps. The black between the bars is the ink. The bar is in the middle of the cell. A GradientMap after the node gives the paper color |
| CrossStitch | Cell Width: StitchSize of the old node. Star 0.85. Shape Size 0.95. Background: Color of the old node | A cross with a soft edge replaces the diagonals of one texel. The read is the cell center, not the cell corner with a wrapping sampler. Invert has no pin |
| Crochet | Cell Width: PixelSize of the old node. Roundness 1. Shape Stretch 0.16. Shape Angle 0.18. Mirror 1. Jitter 0. Edge Cell Width / 4. Background (0, 0, 0, 1) | The Jitter comes from the integer hash of the cell, so it is the same on every machine: the old noise moved the ellipse per pixel, so Jitter 0 is the nearest look. Mirror turns the stitch in a checkerboard, not per column. The old shift of each row is gone. The radial shade, the stripe noise and the hue jitter have no pin |
| Hexagonize | Cell Width: CellSize.x of the old node. Stagger 0.5. Cell Height `0.866 * CellSize.y`. Sides 6 | A plain hex pixelate replaces the partial pixelate weighted by the luma, which needed a second dependent read. Morph has no pin: Flatten below 1 moves every cell alike |
| Hatch_Line | Cell Width: Thickness of the old node. Grid Angle and Shape Angle: Rotation of the old node. Shape Stretch 1. Size By Max. Size Response -1. Shape Size `Threshold / Thickness` of the old node. Flatten 0. Background: BackgroundColor of the old node | A dark area gets a wide line, as a drawing, not a bright area. Size By Max reads the encoded color in place of the square root. The line has the color of the image |
| Hatch_Dot | Cell Width: Density of the old node. Roundness 1. Size By Max. Size Response -1. Flatten 0. Background (1, 1, 1, 1) | Dots in a grid replace the dashes on a slope of 1:5. Size By Max replaces the blue channel. Threshold of the old node has no pin: Shape Size sets the dot size |
| Hatch_Square | Cell Width 8. Grid Angle and Shape Angle: `Rotation / (2 pi)` of the old node. Size By Luma. Size Response 1. Flatten 0. Background (0, 0, 0, 1) | The black lines are the gaps between the squares, and a dark area gets wide lines. One width from the luma replaces the widths from red and green per axis. The old Rotation was in radians. Cell Width 8 replaces Thickness, and Threshold has no pin |
| Hatch_Cross | As Hatch_Square, with Cell Width: Density of the old node, Grid Angle 0.125, Shape Angle 0.125 | A diagonal grid with a width from the luma replaces three fixed tiers of diagonals of one texel |

### Glyph

The atlas on Input 2 is one row of Glyph Count glyphs, from dark to light. A cell is Size composition texels high, and
its width follows the glyph shape of the atlas, so a cell is always the shape of a glyph: 8 by 12 for the charset at
Size 12. A cell center is at the composition center, and the grid does not turn. The cell read is at the texel center of
the cell center. Read and Response select the glyph on the encoded color: the value is `pow(value, Response)`, and the
index stops at the last glyph. The glyph read is at the texel center of the atlas. The coverage of a glyph texel is its
luma times its alpha, as the texture gives it: load the atlas as a plain UNorm texture, not as sRGB. The glyph and
Outside mix in linear light. The alpha of Outside multiplies the alpha of the cell, as the old nodes kept the cell alpha. With no atlas on Input 2, the node gives a pixelate of square cells: the patch must check
that the atlas is connected. A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is
Normal and Mix is (1, 1, 1, 1). R is `CompositionResolution`.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ASCII | Glyphs `Filters/charset_8x12.png`. Glyph Count 176. Size `2 * CharacterSize.y * (1 - GridSize)` of the old node on its half resolution grid (12 at Character Size 4, 6 and GridSize 0). Read Max. Response 5. Colorize 1. Outside (0, 0, 0, 1) | The index stops at glyph 175: the old round reached 176, one glyph past the atlas. The cell and the glyph reads are at the texel centers, not on the texel edges. The cell keeps the 2:3 shape of the glyph. The glyph has the cell color: the old normalize gave 1.73 for a pure color. The power runs on the encoded value, not on the linear value, so the midtones get a glyph. The index takes the floor in place of the round, so it moves by half a step |
| ASCII_Gray | As ASCII, with Colorize 0 | Grayscale of the old node: a white glyph on Outside, with the same corrections. Outside keeps the alpha of the cell, as the old node |
| Halftone_Textured | Glyphs: Texture1 of the old node. Glyph Count 1. Size R.y / NumberOfTiles. Colorize 1. Outside (0, 0, 0, 1) | Halftone 5 of the old node. The tile keeps its own shape on a 16:9 composition. The cell read is at the cell center, not at the cell corner. The tile is the coverage: a colored tile gives its luma. The gain of 2 and Brightness have no pin: add a ColorGrading after the node. Outside keeps the alpha of the cell, as the old node |

### Transform

Transform maps an output position to the input position, a row vector times the matrix: in a product the left matrix
applies first. The patch connects the plain output of the VL Transform node. The composition center is 0 and y points
up. The unit is one composition height: the base multiplies x by the aspect, so a translation in x of the old nodes
Translate and AddonCrop, one texture width, is a times larger. A row names only the pins that it sets. The other pins
keep their defaults: Transform identity, Sample Mode Linear, Blend Mode Normal and Mix (1, 1, 1, 1). In the rows, a is
R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Transform | Transform: the Transform of the old node. Sample Mode: the Interpolation Mode of the old node, Sampler as Linear | The turn keeps the composition aspect: the old node turned in texture units, so a turn sheared a wide image. A translation of 1 is one composition height. The read clamps: the old sampler could wrap |
| TransformSRT | Transform Scale (the Scale of the old node) * RotationZ (the Rotate of the old node, in cycles) * Translate (the Translate of the old node) | The same corrections as Transform |
| Translate | Transform Translate (a * the Translate X of the old node, minus the Translate Y of the old node): the old node moved y down | The read clamps: the old sampler could wrap |
| Rotate | Transform RotationZ (the Rotate of the old node, in cycles) | The turn keeps the composition aspect, as Transform |
| Scale | Transform Scale (the Scale of the old node) | The read clamps: the old sampler could wrap |
| AddonCrop | Sample Mode NearestNeighbor, or the Mode of the old node. Transform Scale (Size) * Translate (a * (TopLeft.x + Size.x / 2 - 0.5), 0.5 - TopLeft.y - Size.y / 2): TopLeft is y down | Crop is a preset of Transform, not its own node. The crop gets the Blend Mode and Mix pins of every filter |

### Displace

Mode sets what the map on Input 2 holds. Vector: an offset in red and green, around Neutral. Height: one value, read
with Map Read; the offset is its slope from two neighbour reads, Step map texels away. Normal: a normal in red, green and
blue; the offset is the x and y of the unit normal. Direction: one value; the offset is the value minus Neutral, along
Angle. Radial: one value; the offset points away from the composition center and grows with the distance. The map is
read in linear and then encoded, as Alpha From of SetAlpha: an 8 bit sRGB map gives the values it stores, so Neutral
128/255 gives no offset, and a float picture gives the values the user sees, so a float map sets 0.5. The map read is at
the position of the pixel: the texel center of a map of the tile size, with Map Space Tile, or of the composition size,
with Map Space Composition. Amount is in composition heights, the same in x and y, and 0 gives the exact input. A
positive y reads below, so the picture moves up, as the old Displace. Angle turns the offset counterclockwise, in
cycles. Chromatic reads red at the offset times 1 - Chromatic and blue at the offset times 1 + Chromatic, with two more
reads. ShiftRGB, a split per channel with a hue turn, is its own file in phase 7. The read of the input clamps at the
edge of the tile. With no map on Input 2, the node gives the exact input. A row names only the pins that it sets. The
other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Displace | Mode Vector. Neutral: the Offset of the old node, 128/255 for an 8 bit map. Amount: OffsetScale.y of the old node | A neutral 8 bit map gives the exact input: the old 0.5 moved the picture 0.4 px and softened it. A float picture map is encoded before the compare. One Amount in composition heights moves x and y alike: the old node moved x by a part of the width, a times more on a wide composition. The read clamps: the old sampler of VL.Addons wrapped |
| Displace_Normal | Mode Normal. Amount: Offset times OffsetScale of the old node, divided by 2 (0.025 at the old defaults) | The normal map is a texture on Input 2 in place of a ComputeFloat4 pin. The offset is the x and y of the unit normal, so the blue channel sets the length. The neutral is 128/255, not 0.5. One Amount in composition heights moves x and y alike: the old node moved x a times more on a wide composition. The read clamps in place of the mirror sampler |
| Displace_Height | Mode Radial. Map Read Luma. Neutral 0. Amount: the Amount of the old node | The height map is a texture on Input 2 in place of a ComputeFloat4 pin. Rec.709 luma on encoded values replaces the luminance of the linear color. The read clamps in place of the mirror sampler |
| DistortFlow | Mode Height. Map Read Max. Angle -0.25. Step: 2 ^ (6 * MapSmooth) of the old node, 8 at its default. Amount: set by eye | The flow runs along the lines of equal value, as the old node, from two neighbour reads in place of four reads on a mip. MapSmooth has no pin: put a Blur on the map. Iterations has no pin: one step. Max reads the encoded color without the alpha weight. One Amount in composition heights moves x and y alike: the old node moved x a times more on a wide composition. The read clamps: the old sampler wrapped |
| DisplaceWarp | Mode Direction. Map Read Red. Neutral 0.5. Angle -0.125, the diagonal of the old node. Amount: 0.1 * Width * a of the old node | The length of the offset follows the value in a straight line, in place of the sine of the folded value. Angle sets the direction: the sine of one value moved the old picture on the diagonal only. Twirl, Direction and MapSmooth have no pin |
| DisplaceChannel Red, Green, Blue, Alpha, RedGreen, RedBlue, GreenBlue | As Displace. Mix: 1 on each moved channel, 0 on the others, for example (1, 0, 0, 0) for Red and (0, 1, 1, 0) for GreenBlue | The channel modes move a channel of the input, not of the map: Mix keeps the other channels of the input |
| DisplaceChannel Hue, Saturation, Value, Lightness, Black | As Displace. Blend Mode Hue, Saturation, Value, Lightness, and Value for Black. Mix (1, 1, 1, 0). Compute Alpha off | The component modes of the Blend stage take the moved component and run on the encoded color, not on the linear color. Mix alpha 0 keeps the alpha of the input, as the old node |
| DisplaceChannel Cyan, Magenta, Yellow | As Displace. Blend Mode Red, Green, Blue. Mix (1, 1, 1, 0). Compute Alpha off | Close, not the same: the old node kept the black of the input and moved one ink. Mix alpha 0 keeps the alpha of the input, as the old node |

### Lens

All effects turn around one Center, in composition heights: 0 is the composition center and y points up, as the
Transform. Radius is the reach of the lens. Softness sets the fade from Center to Radius: 0 is a hard edge at Radius, 1
is a smooth fade from the center. Twirl turns the picture counterclockwise, in cycles at the center. Magnify scales the
read by `lerp(1, 2 ^ -Magnify, weight)` on x and on y apart: (1, 1) doubles the size at the center, (-1, -1) halves it,
(1, 0) stretches x only. Rings moves the read along the distance by
`Rings * weight * sin(2 pi (RingCount * distance / Radius - RingPhase))`. With Twirl, Magnify and Rings at 0, the node
gives the exact input. The unwrap of the old PolarToCartesian is its own file, `CMiXPolarToCartesian`. The
read clamps at the edge of the input. A row names only the pins that it sets. The other pins keep their defaults, Blend
Mode is Normal and Mix is (1, 1, 1, 1). a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Twirl | Twirl: the Angle of the old node divided by 2 pi. Radius: the Radius of the old node. Softness 1. Center (a * Center.x, -Center.y) of the old node | The turn keeps the composition aspect: the old node turned in texture units, so a twirl sheared a wide image. The read clamps in place of the mirror sampler |
| Magnify | Magnify: log2 of the Magnification of the old node on x and on y (1, 1 at its default). Radius: the OuterRadius of the old node. Softness: 1 - InnerRadius / OuterRadius (0.5 at its defaults). Center (a * (Center.x - 0.5), 0.5 - Center.y) of the old node | The lens is a circle in composition heights: the old node measured the distance in texture units, so the lens was an ellipse on a wide image. A smoothstep replaces the cosine of the fade |
| Rings | Rings: the amplitude, for example 0.01. RingCount 8. Softness 1 | New. A radial ripple around Center. Muffy, a ripple along each axis, is its own file |

### PolarToCartesian

PolarToCartesian unwraps the input around Center, in composition heights: 0 is the composition center and y points up,
as the Transform. x of the output, 0 to 1, is one turn counterclockwise from straight up. y of the output, top to
bottom, is the distance 0 to Radius. Angle turns the start of the circle, in cycles. Amount moves the read from the pixel
to the polar position. At the default, Amount 0, the node gives the exact input. The read clamps at the edge of the
input. A row names only the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| PolarToCartesian | Amount: the Interpolation of the old node (1 at its default). Radius 0.5. Center (a * Offset.x, -Offset.y) of the old node | The circle is round in composition heights: the old node read an ellipse that filled the width of a wide image. Offset moves the center of the circle, not the whole read. The read clamps in place of the repeat sampler |

### Wave

A wave runs along Angle, in cycles counterclockwise with y up, as the Transform: at Angle 0 it runs along x and moves
the read along y. The value of the wave at the position s along it, in composition heights from the composition center,
is `Shape(Frequency * s - Phase)`, from -1 to 1. Shape starts from a triangle with its top at `0.5 + 0.5 * Skew` of the
cycle, so Skew 1 is a saw. Sharpness 0 gives `sin(pi / 2 * triangle)`, the sine. Sharpness -1 gives the triangle, and
between -1 and 0 the shape is a lerp of the two. Above 0 the sine is scaled by `1 / (1 - Sharpness)` and clamped, so
Sharpness 1 is a square. The read moves by Amplitude times the value, in composition heights: across the wave at
Direction 0, along the wave at Direction 1, on a lerp of the two between. Amplitude, Frequency and Phase are float2: x
is the wave along Angle, y is the cross wave, turned a quarter turn counterclockwise, with its own amplitude, frequency
and phase. A row that gives one value for one of the three sets its x, and the y of Amplitude stays 0. Noise moves the phase by a value noise along the wave, from -Noise to
Noise cycles, with NoiseScale cells per composition height. Octaves chains up to 8 waves: each octave reads at the
position that the octave before gives, with twice the frequency and OctaveScale times the amplitude. With Amplitude 0,
the node gives the exact input. The read clamps at the edge of the input. A row names only the pins that it sets. The
other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). W, H and T are the Width, the Height and
the Time of the old node. a is R.x / R.y. k is `lerp(0.5, 45, W)` and k1 is `lerp(1, 45, W)`, the old frequencies. sz is
`2 ^ (3 + Frequency + Shape * Iterations / 2)` of the old DistortSin.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Wave_Warp_Sine | Angle -0.25. Frequency `k / (2 pi)` (0.79 at W 0.1). Amplitude `a * H`. Phase `-(T + k * (0.5 - H)) / (2 pi)` | The read moves along x only: the old node added one value to x and y, so it moved the picture on the diagonal. The old shift of the whole picture by H is gone. Phase starts the wave where the old wave started, at H in place of the center. The amplitude takes a: the old node moved x in parts of the width. The read clamps in place of the mirror sampler |
| Wave_Warp_Triangle | Angle -0.25. Sharpness -1. Frequency k1. Amplitude `a * H / 2`. Phase `-(T + k1 * (0.5 - H)) - 0.25` | As Wave_Warp_Sine. The wave goes from -1 to 1 around the input, not from 0 to 1. The old triangle was a quarter cycle off: the Phase takes it |
| Wave_Warp_Square | Angle -0.25. Sharpness 1. Frequency k1. Amplitude `a * H / 2`. Phase `-(T + k1 * (0.5 - H)) + 0.5` | As Wave_Warp_Triangle. The old sine took radians and the other shapes cycles: Frequency is in cycles for every shape. The old square was half a cycle off: the Phase takes it |
| Wave_Warp_Saw | Angle -0.25. Sharpness -1. Skew 1. Frequency k1. Amplitude `a * H / 2`. Phase `-(T + k1 * (0.5 - H)) + 0.5` | As Wave_Warp_Triangle. A negative Amplitude gives the falling saw. The old saw was half a cycle off: the Phase takes it |
| Wave_Warp_Noise | Angle -0.25. Sharpness -1. Frequency 0. Noise 0.25. NoiseScale 200 * W. Amplitude `a * H / 2` | The offset is a smooth value noise along y in place of a hard random band per row, and the noise hashes the composition position in place of a sine hash of the UV. T has no match: the noise does not change in time. The old offset was from -H to 0 on x and on y, so it shifted the picture and moved it on the diagonal. The new offset is around the input, on x only |
| DistortSin | Angle -0.25. Frequency `sz / (2 pi)` on x and y (1.96 at the defaults). Amplitude `Amount / sz` on x and y (0.04 at the defaults). Phase `-(Phase + 0.5 * sz) / (2 pi)` of the old node, x and y. Octaves: Iterations. OctaveScale 0.5 | One frequency in composition heights for x and y: the old wave along x was stretched by the aspect. The amplitude on x is a times smaller than the old one: the old node moved x in parts of the width. Each octave doubles the frequency: the old Shape set a ratio of `2 ^ -Shape` per iteration. The Phase starts the waves where the old waves started, at the composition corner in place of the center. The unused map on Texture1 is gone |

### Blur

Amount is the blur in one value, 0 to 1, as the Strength of the old node: with `lod = Amount * L` it adds
`2.6 * 2 ^ lod` texels to Radius and `lod - 1` to Mip, so Amount alone gives the look of the old chain. Samples taps lie on a disk of Radius composition texels: tap i is at the distance `sqrt(i / Samples) * Radius` and at
the angle `i * pi * (3 - sqrt(5))`, a Vogel spiral, so each tap covers the same area. The first tap is at the center.
Every tap reads the input at the mip level Mip. Reduce -1 gives the min of the taps, 0 the mean, 1 the max; a value
between is a lerp of the mean and the end. Reduce By Channel takes the min or the max of each channel. Reduce By Pixel
takes the whole tap with the lowest or the highest Read value: its color and its alpha. The weight of a tap in the mean
is `lerp(1, (1 - d * d) ^ 2, Softness)`, with d the distance of the tap as a fraction of Radius: 0 is a flat disk, 1 falls
smoothly to 0 at the edge. The min and the max take no weight. The kernel reduces the alpha with the color, as the old
blurs do. A blur is an amount of light, so it runs on linear values. With Amount, Radius and Mip at 0, the node gives the
exact input. A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is
(1, 1, 1, 1). S is the Strength of the old node, W its Width, L is `log2(max R)`. A Mip below 0 reads level 0.

| Preset | Pins | What the preset corrects |
|---|---|---|
| AddonBlur | Amount S. Samples 48 | One node replaces the chain of AddonBlurPass1, 2 and 3: 48 taps fill a disk as wide as the whole chain, and the level comes from the composition, not from the size of the tile |
| BlurNoMips | Radius `3.1 * 2 ^ (S * L)`. Softness 1. Samples 64 | The taps fill a disk with a smooth weight in place of 9 taps at two distances, and the offset comes from the composition, not from the size of the tile |
| BlurMips | Mip `S * L` | The level comes from the composition, so every machine reads the same level |
| BlurMax | Reduce 1. Reduce By Channel. Radius `0.93 * (2 * 2 ^ (W * L) + 2 ^ (0.75 * W * L))`. Mip `W * L - 2`. Samples 32 | One node replaces the three passes, and Radius is the reach of the three passes together, and the max starts at the first tap, not at 0, so a negative value of a float input stays |
| Dilate | Reduce 1. Reduce By Pixel. Read Luma. Radius `Size * Separation`. Samples `min((2 * Size + 1) ^ 2, 64)` | The taps fill a disk, the luma is Rec.709 on the encoded color in place of Rec.601 on the linear color, the picked tap gives its alpha too, and MinThreshold and MaxThreshold have no pin: every pixel takes the picked tap. The old Shape pin, Box by default, has no pin |
| Erode | Reduce -1. Reduce By Pixel. Read Luma. Radius `Size * Separation`. Samples `min((2 * Size + 1) ^ 2, 64)` | As Dilate, with the tap of the lowest luma. The old Shape pin, Box by default, has no pin |

### Motion

Samples taps lie on one path from each pixel. Tap i has the place `t = (i + 0.5) / Samples` and the place
`s = t + Spread - 1` on the path, so Spread 0 puts all taps behind the pixel, 0.5 centers them on it and 1 puts them
all ahead. The path is the sum of four motions, each 0 at its default. Length: a straight line of Length composition
heights along Angle, in cycles counterclockwise with y up, as the Transform. Zoom: toward or away from Center, the tap
at `distance * (1 + Zoom * s)`, so a positive Zoom points away. Spin: an arc around Center of `Spin * s` cycles,
counterclockwise. Flow: `Flow * s` times the vector of the FlowMap on Input 2, in composition heights. The map is read
once at the position of the pixel, in linear and then encoded, as the Vector mode of Displace: red points right and
green points down, around FlowNeutral (128/255 for an 8 bit map, 0.5 for a float map). Center is in composition
heights, 0 is the composition center and y points up. Every tap reads the input at the mip level Mip. The result is the
mean of the taps with the weight `lerp(1, (1 - d * d) ^ 2, Softness)`, with d the distance of the tap from the middle of
the path as a fraction of half the path: 0 is flat, 1 falls smoothly to 0 at the ends. The alpha is reduced with the
color, as Blur. A blur is an amount of light, so it runs on linear values. With Length, Zoom, Spin and Flow at 0 and Mip
0, the node gives the exact input. The read clamps at the edge of the input. A row names only the pins that it sets. The
other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). a is R.x / R.y. A row that names no Samples
keeps the default, 16 taps. The Aspect pin of the old nodes has no pin: the path keeps the composition aspect.

| Preset | Pins | What the preset corrects |
|---|---|---|
| BlurDirectional | Length `a * Strength * length(Direction)` (0.125 a at the old defaults). Angle `atan2(Direction.y, Direction.x) / (2 pi)`. Spread `0.46875 - SampleCenter.x / 2` (0.22 at the old default). Softness 0 | The taps of the old 16 at the same places. One Spread replaces the SampleCenter of two values, which bent the path when x and y differed. Pass0 and Pass1 were the same node: BlurPass was never called. The read clamps at the edge of the tile |
| BlurRadialPass | Center `(0.5 * a * Center.x, 0.5 * Center.y)` of the old node. Zoom `-0.69 * Zoom` of the old node. Spin `Rotate / (2 pi)`. Spread `0.75 - 0.5 / Samples` (0.71875 at 16 taps). Softness 0 | The spin taps at the same places as the old 16. The zoom is linear in the distance in place of a power of 2: close up to a Zoom of 1 of the old node |
| BlurFlow | Flow: set by eye. Spread 0.96875. Softness 0. A vector map on Input 2 | The flow is the vector of the map in red and green, in place of the turned slope of the green of a height map: make the vector map in the patch. The path keeps the aspect: the old node measured it in texture units. MapSmooth and Direction have no pin: put a Blur on the map. Flow replaces Width. Strength had no effect |
| Blur_Radial_3D | Center `(a * x / 2, y / 2)` from the point that the patch projects, x and y divided by w. Zoom: the Zoom of the old node. Spread `0.5 / Samples`. Samples `min(Iteration, 64)`. Softness 0 | The patch projects the point and divides by w: the old node divided by z. The taps keep an equal weight: Fade has no pin. 64 taps in place of 80 at most |
| Glow_Radial | Center `(a * Direction.x, -Direction.y)` of the old node. Zoom: the Density of the old node. Spread 0. Samples 32. Softness 0. Blend Mode Add. Mix `(0.4 * Weight * (1 - Decay ^ 32) / (1 - Decay) * Color.rgb, 0)` | The 32 taps run: the old loop ran its body once. The taps keep an equal weight in place of the decay per tap. Exposure has no pin: put a ColorGrading after the node. Mix alpha 0 keeps the alpha of the input |

### Spread

Count copies of the input lie around each pixel. Copy i has the offset `Width * lerp(lerp(line, circle, Curve), random, Jitter)`
in composition heights, with y up. On the line, copy i is at `2 * (i + 0.5) / Count - 1` along Angle, so the copies lie
evenly from -Width to Width. On the circle, copy i is at the angle `Angle + i / Count` cycles, counterclockwise. The random
place is a point in the unit disk from the hash of i and Seed, the same for every pixel and on every machine.
Every copy reads the input at the mip level Mip. The copies fold one by one:
`fold = Blend(fold, copy, 1 - Fade * i / (Count - 1), Compute Alpha, Tap Blend)`. The fold starts at the first copy, so the
first copy enters as it is in every mode, as it did over the transparent start of the old nodes. Normal shows the last copy.
A spread is an amount of light, so it runs on linear values. The pivot modes of Tap Blend encode inside the blend, as the
Blend stage. The alpha of the result is the alpha of the fold. With Width 0 and Mip 0, the node gives the exact input. The
read clamps at the edge of the input. Tap Blend has the order of the type pin of the old nodes. A row names only the pins
that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| CircleSpread | Curve 1. Width `Width.y / 2` of the old node. Angle `-Phase`. Count and Tap Blend: the Count and the type of the old node | The circle is round with the aspect of the composition: the old Width had two values in texture units. The copies run counterclockwise with y up: the old ones ran clockwise on the screen. Factor has no pin: the copies go around the whole circle, as Factor 1. Center has no pin: the Transform moves the read. The read clamps: the old sampler wrapped |
| LinearSpread | Curve 0. Width `a * Width / 2` of the old node. Count and Tap Blend: the Count and the type of the old node | The length is in composition heights, so it is the same on every tile: the old Width was in tile texture units. Angle turns the line: the old line was horizontal only. Phase has no pin: Phase 0. Center has no pin: the Transform moves the read |
| RandomSpread | Jitter 1. Width `Width.y` of the old node. Seed: the Seed of the old node. Count and Tap Blend: the Count and the type of the old node | Sharp copies at one place each for the whole picture, as the old node. The places are in a round disk, not in a box of two widths, and come from an integer hash in place of a sine hash. Center has no pin: the Transform moves the read |

### Edge

Method finds the edge from taps at Radius composition texels on both axes. Every tap reads the input at the mip level
Mip. Sobel has the weights 1, 2, 1, times 3/4. MotorSaw is the center times 5 less five neighbours, times 3. AieKick is
the color times the length of its change to the right tap and to the lower tap, times 5. CharcoalTinted is the type 3 of
the old Edge node: `(1 - f) * f * color * 10`, with f the sum of the channel changes to the right tap and to the lower
tap, less 0.1. Charcoal is the old Charcoal node: that sum alone. The edge is light, so the methods, Gain and Threshold
run on linear values. The edge value is `max(Gain * edge - Threshold, 0)`; Softness rounds the knee. Desaturate 1 takes
the luma of the edge. The value is clamped to 0 to 1 and encoded, and each channel looks up its own position on the
ramp. The alpha looks up the position of the luma, times the alpha of the input. With no ramp, the edge value is a grey.
A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is
(1, 1, 1, 1). B, C, Bg, Ed and r are the Brightness, the Contrast, the BackgroundColor, the EdgeColor and the Radius of
the old node. Desaturate is 1 when the old Desaturate was on.

Every Edge row corrects the same four things. The mip comes from the Mip pin: the old node took `log2(max R) * r`,
which read the 1 by 1 mip at Radius 1 and found no edge. The taps are r composition texels on both axes: the old ones
were 1.78 times wider on x on a 16:9 composition. The value is clamped before the ramp: the old lerp of Bg and Ed was
not clamped. The alpha of the result is the alpha of the ramp times the alpha of the input: the old alpha became 1. The two stop ramp blends Bg and
Ed in encoded space, as every ramp; the old lerp was linear.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Edge_Sobel | Method Sobel. Radius r. Mip `max(log2(r), 0)`. Gain `(B + 1) * (C + 1)` (4 at the old defaults). Threshold `C / 2` (0.5). Ramp Bg to Ed | The kernel has the Sobel weights: the old one had the weights 1, 1, 1, so a diagonal edge differs |
| Edge_MotorSaw | Method MotorSaw. Radius, Mip, Gain, Threshold and Ramp as Edge_Sobel | The fifth neighbour is at (0, Radius): the old one was at 0.001 of the tile, so it changed with the size of the tile |
| Edge_AieKick | Method AieKick. Radius, Mip, Gain, Threshold and Ramp as Edge_Sobel | The change to the taps at Radius replaces `fwidth`, so the tiles need no 2^L alignment and Radius sets the width |
| Edge_Charcoal | Method CharcoalTinted. Radius 1. Mip `max(log2(r), 0)`. Gain, Threshold and Ramp as Edge_Sobel | The step is one composition texel in place of one tile texel, and the alpha is not the square of the input alpha times 10 |
| Charcoal | Method Charcoal. Radius: the Strength of the old node. Threshold 0.2. Ramp Bg to Ed | The fixed 0.2 is the Threshold, and the step is in composition texels in place of tile texels |

### Convolution

Row0, Row1 and Row2 are the top, the middle and the bottom row of the kernel, each from left to right. Each weight
multiplies one tap, Radius composition texels away on each axis, at the mip level Mip. The kernel is light, so it runs
on linear values. With a Bias other than 0, the kernel runs on encoded values, as the Overlay of the Blend stage.
Normalize 1 divides the sum of the taps by the sum of the kernel when that sum is not 0; Normalize 0 keeps the raw sum.
Bias is a level added after: it is encoded, so 0.5 is mid grey. The result is clamped at 0 and not at 1. The clamp
comes before the Blend stage, because the encode of a value below 0 gives NaN. The alpha of the result is the alpha of the input: a convolution of the alpha gives dark fringes. A row names
only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). C is the
Contrast of the old HighPass node.

| Preset | Pins | What differs |
|---|---|---|
| Convolution | Row0 (0, 1, 0). Row1 (1, -3, 1). Row2 (0, 1, 0) | The fixed kernel of the old node is now three pins. The old Multiplier 0.1 made the result a tenth as bright: for that look, set Normalize 0 and multiply the rows by 0.1. The old alpha was convolved too. The taps are composition texels in place of tile texels |
| HighPass | Row0 (-C, -C, -C). Row1 (-C, 8 C, -C). Row2 (-C, -C, -C), with C 0.5 at the old default. Bias 0.5. Blend Mode Overlay | The center less the mean of the eight neighbours, times 8 C. The Blend stage of the base does the Overlay step of the old node; the old Composite off is Blend Mode Normal. The lower right tap is at (Radius, Radius): the old one used the x step for y. Bias is encoded, so a flat area gives mid grey and the Overlay leaves it as it is |
| Sharpen3x3 | Row0 (0, -1, 0). Row1 (-1, 5, -1). Row2 (0, -1, 0) | New. The classic sharpen kernel: the sum is 1, so a flat area keeps its brightness |
| Emboss | Row0 (-2, -1, 0). Row1 (-1, 0, 1). Row2 (0, 1, 2). Bias 0.5 | New. The classic emboss kernel with the center 0: the sum is 0, so a flat area is mid grey and an edge turns light where its lower right side is brighter. With the center 1 and Bias 0, the relief lies on the input |

### Sharpen

Level i of Levels reads the input at the mip `i + 1 + Radius`, at the pixel. The detail is the input less the weighted
mean of these blurs. The weight of level i is `2 ^ (-i * Shape)`: Shape 0 gives equal weights, a positive Shape favours
the fine levels, a negative Shape the coarse levels. Combine Add gives `src + Amount * detail`, Combine Multiply gives
`src * (1 + Amount * detail)`. A sharpen is light, so it runs on linear values. Clip 1 clamps the result to 0 to 1; Clip 0
clamps it at 0 only. The alpha of the result is the alpha of the input: a sharpened alpha gives fringes. A row names
only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). A is the
Amount of the old node.

| Preset | Pins | What differs |
|---|---|---|
| UnsharpMask | Combine Add. Levels 7. Shape: the Shape of the old node. Amount `2 * A`, 0.5 at the old default | The levels are whole mip levels from the composition in place of a fraction of the size of the tile, so every machine reads the same levels. The old Gamma curve and Saturation have no pin: the detail is linear and keeps its color. The old node divided the detail by `1 + c`, with c the input color: the division is gone. MinRadius and MaxRadius have no pin: Levels and Radius set the levels |
| Sharpen | Combine Multiply. Levels 1. Amount `60 * A`, 6 at the old default | The detail of the first blur multiplies the input in place of a power of 2 of a grey detail. The factor 60 is close to the old `128 * ln 2 / (1 + src)` on a mid tone. Radius is a mip offset in place of a fraction of the size of the tile. The Gamma pin of the old node has no pin |

### NormalMap

The height of a pixel is the value that Read gives. The read is encoded: the slope is the slope of the level the user
sees. The slope is the change of the height from `-Radius` to `+Radius` on each axis, a Sobel of eight taps divided by 4,
so a step of 1 gives 1. The normal is `normalize(-slope * Strength, 1)`, with x right and y down: the axes of Displace.
Shape adds glow levels: level i reads at `Radius * 2 ^ i` composition texels on the mip `Mip + i`, with the weight
`Shape ^ i`, for Levels levels, 1 to 7. The slope is the weighted mean of the levels. Shape 0 gives a plain normal map.
FlipY 1 points y up, the green convention of other tools. The output is a data texture: the stored value of an 8 bit
sRGB map is `n * 0.5 + 0.5`, so a flat normal is (128, 128, 255) and Displace Mode Normal reads it back. On the same
height, Displace Mode Normal moves the picture downhill and Mode Height moves it uphill, because a normal points away
from the slope. The alpha of the result is the alpha of the input.
A row names only the pins that it sets. The other pins keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1).
r, D and S are the Radius, the Depth and the Shape of the old node.

| Preset | Pins | What differs |
|---|---|---|
| NormalMap | Read Luma. Strength `2 ^ D`, 2 at the old default. Radius r. Mip `max(log2(r), 0)`. FlipY 1 | The old node wrote the slope in place of the normal: its green points y up, so FlipY 1 keeps it, and its red pointed toward the higher side, which no normal map does, so red is corrected. The slope is a Sobel of the encoded luma in place of the difference of two means divided by the root of their sum. The old node wrote `n + 0.5`, so a strong slope clipped. The taps are composition texels in place of tile texels |
| NormalGlow | Read Max. Radius 1. Mip 1. Shape `2 ^ -S`, 1 at the old default. Levels 7. Strength D, 1 at the old default | Strength scales the mean slope in place of a power curve of the summed slopes, so the relief far from an edge differs. The glow has up to 7 levels in place of up to 14; Levels takes the place of Max Radius. The levels are mip levels of the composition in place of a fraction of the size of the tile. The slope is a Sobel of eight taps in place of two taps per axis. The old y slope was multiplied by the square root of the aspect. The old node stored `slope * dd + 0.5`, not a normal |

### Kuwahara

The disk of Radius composition texels has Sectors equal wedges; wedge i has its axis at the angle `i / Sectors` cycles.
Tap j of Samples is at the distance `sqrt((j + 0.5) / Samples) * Radius`, so each tap covers the same area of the wedge,
and the golden ratio spreads the taps across the wedge. Every tap reads the input at the mip level Mip. Weight sets the
weight of a tap in its sector, with u along the axis of the wedge and v across it, both as a fraction of Radius. Gaussian
is `exp(-4.5 * (u * u + v * v))`, a sigma of Radius / 3. Polynomial is `max(u + 0.1 - eta * v * v, 0) ^ 2` times that
Gaussian, after Kyprianidis, with `eta = (0.1 + cos(pi / Sectors)) / sin(pi / Sectors) ^ 2`: the weight falls to 0 at the
outer corners of the wedge. Each sector gives the weighted mean m and the variance of its taps; s is the standard
deviation of the Rec.709 luma of that variance in 8 bit steps, `255 * sqrt(variance)`, at most 255. The result is
`sum(m / (1 + s ^ Sharpness)) / sum(1 / (1 + s ^ Sharpness))`: a flat sector counts much more than a sector across an
edge. Sharpness 0 gives the plain mean of the sectors; Sharpness is clamped to 12, where the result comes near the sector
with the lowest variance. A smoothing is light, so the means and the variances use linear values. The alpha is reduced with
the color, as Blur. With Radius 0, the node gives the exact input. A row names only the pins that it sets. The other pins
keep their defaults, Blend Mode is Normal and Mix is (1, 1, 1, 1). r is the Radius of the old node, 16 at its default.

Both rows correct the same four things. The weighted mean replaces the pick of the sector with the lowest variance, so no
hard step shows where two sectors are almost as flat. The taps are composition texels in place of tile texels. The alpha is
reduced with the color: the old alpha was 1. The variance is the Rec.709 luma of the linear variance in place of Rec.601.

| Preset | Pins | What differs |
|---|---|---|
| Papari | Weight Gaussian. Radius r. Samples 32. Mip `max(log2(r / 8), 0)`, 1 at the old default | The 32 taps of a sector cover the wedge evenly in place of 5 angles on each ring of 1 texel, so the node reads 256 taps in place of 640 at the old default |
| PolynomalWeighting | Weight Polynomial. Radius r. Samples 32. Mip `max(log2(r / 8), 0)`, 1 at the old default | The polynomial is in the coordinates of the wedge, as a fraction of Radius, with eta from the width of the wedge: the old one took the texel offset on the axes of the picture, so each sector had another weight and a big Radius gave a huge weight to the far taps |

### Noise

The noise reads the position `(cuv * aspect * Scale + Offset, Time)`: Scale cells per composition height, square cells
on any composition, and Time as the third axis, so the noise changes smoothly in time. Kind Value is a value noise,
Kind Gradient (the default) a Perlin style gradient noise, both from 0 to 1. Kind White is one hash per integer composition texel and
per whole unit of Time, so a frame counter on Time gives new grain each frame: Scale, Offset and Transform do not apply to it. Contrast scales the noise around 0.5, then Bias
adds to it. The noise is a level: 0.5 shows as mid grey, so the lerp from ColorA to ColorB runs on encoded colors and
decodes at the end. The alpha is the lerp of the two alphas. A row names only the pins that it sets. The other pins keep
their defaults. Z is the Z of the old node, s its Seed.

| Preset | Pins | What differs |
|---|---|---|
| Noise | Scale 4. Offset: the Offset of the old node times Scale. Time Z. ColorA (0, 0, 0, 0) | The old perlin went from -1 to 1, so the lower half clipped to ColorA; the new noise goes from 0 to 1. The cells are square in place of 4 by 4 per composition. The lerp of the colors is encoded. Type valueNoise is Kind Value; the other types of the old node have no Kind. The old Offset was in UV before Scale. The integer hash replaces the hash of the old node, so the random pattern is another one |
| Grain_Source | Kind White. Seed s. ColorB (0, 1, 0, 1) | The integer hash of the composition texel replaces the sine hash of the UV, so the grain is the same on every machine and the same in every tile. One hash replaces the luma of three. Time steps the grain |

### Fbm

Fbm sums Octaves octaves of the noise of Kind (Value, or Gradient by default) at the position of Noise. Each octave multiplies the
frequency by Lacunarity and the amplitude by Gain. Ridged 1 folds each octave to `1 - abs(2n - 1)`, a value between is a
lerp. The sum is divided by the sum of the amplitudes, so it stays in 0 to 1. Contrast, Bias and the colors are as in
Noise. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What differs |
|---|---|---|
| Fbm | The defaults | New. A fractal noise, soft clouds |
| Ridged | Ridged 1 | New. Sharp ridges where each octave crosses 0.5 |

### Voronoi

Voronoi reads the position `cuv * aspect * Scale + Offset`: Scale cells per composition height, square cells on any
composition. Each cell has one point from the integer hash of the cell and Seed. The point turns on a circle of radius
0.25 cell around a hashed center, and Time 1 is one turn, so the points move smoothly with the shared time pin. Jitter
0 puts every point on its cell center. Metric is Euclid, Manhattan or Chebyshev. Output Distance is the distance to the
nearest point, Border the second distance less the first, CellId a flat hash per cell, Inside `Inside` rings from the
cell border to the point. InsideFade 1 fades the rings out toward the border. Contrast, Bias and the colors are as in
Noise. A row names only the pins that it sets. The other pins keep their defaults. For a band of width w that fades
over f (f at least 0.01): Contrast `1 / f`, Bias `(0.5 - w) / f - 0.5`, so the value is 0 below w and 1 above w + f.
The old Size is cells per composition, so Scale is Size.y. The old Time was in radians, so Time is the old Time / 6.283.

| Preset | Pins | What differs |
|---|---|---|
| Voronoi_Border | Output Border. w 2 LineWidth, f 2 LineFade. ColorA the old ColorB, ColorB the old ColorA | The line is where the two nearest points are at the same distance: the second distance less the first is about twice the old distance to the border, so it works with every Metric. The integer hash replaces the sine hash, so the points are the same on every machine. The edge is a linear ramp in place of the old smoothstep. The old points moved over the whole cell on ellipses: the new points turn on a circle of 0.25 cell |
| Voronoi_Chebyshev | Metric Chebyshev. Output Border. w, f, ColorA and ColorB as Voronoi_Border | The Chebyshev mode of the old node, with the corrections of Voronoi_Border |
| Voronoi_Dots | Output Distance. w PointSize, f PointFade. ColorA the old ColorB, ColorB the old ColorA | The dot is round on any composition: the cells are square. The integer hash replaces the sine hash. The edge is a linear ramp in place of the old smoothstep. The old points moved over the whole cell on ellipses: the new points turn on a circle of 0.25 cell |
| Voronoi_Inside | Output Inside. Inside: the old Inside / 12.57. InsideFade 1. ColorA the old ColorB, ColorB the old ColorA | The rings go from 0 to 1. The old value grew without a limit with InsideFade and went below 0, and the old defaults gave a flat ColorB |

### Grid

Grid is the lattice of `CMiXLatticeCells`: Size composition texels between two cell centers, Row Height times Size
between two rows, each row moved by Stagger cells, turned by Grid Rotation around the composition center. A cell center
is at the composition center, so the grid is the same on every machine. Shape Lines draws a line of Line texels on the
cell borders, Dots a dot of radius Dot times Size at each center, Cells a flat hash per cell from Seed. Softness is in
composition texels, and the soft edge of a line or a dot mixes in linear light. The value of Cells is a level, so its lerp
runs on encoded colors. ColorA is the background, ColorB the line or the dot. A row names only the pins that it sets. The
other pins keep their defaults. R is `CompositionResolution`.

| Preset | Pins | What differs |
|---|---|---|
| Square | Size R.y / Scale.y. Line `(1 - SquareSize) * Size`. ColorA the old SquareColor, ColorB the old BackgroundColor | The squares are the cells between wide lines. The cells are square on any composition, and a cell center is at the composition center. Softness 1 replaces the hard step. The alpha is the lerp of the two alphas: the old alpha was the alpha of SquareColor everywhere |
| Hex | Size `1.732 * R.y / CellCount.y`. Stagger 0.5. Row Height 0.866. Line `2 * CellSize * R.y / CellCount.y`. ColorA the old CellColor, ColorB the old BackgroundColor. Softness 0 | The cells are regular hexagons on any composition: the old Aspect pin had no effect. The old default CellSize 5 covered every cell with the background; the new default shows the lines. The old file wrote with `[DontConvertToSRgbOnWrite]`, and the new file does not: a live check shows whether this changed the old output |

### Gradient

Gradient gives each pixel a position t from 0 to 1. Kind Linear reads the composition position along Orientation:
Horizontal from left to right, Vertical from top to bottom, and Flip turns it end to end. Kind Radial is the distance
from Center over Radius, Kind Angular the angle around Center in cycles from Angle, Kind Diamond the sum of the two
axis distances from Center over Radius. Center and Radius are in composition heights, so a circle is round on any
composition. The position is a level: Gamma is `pow(saturate(t), 1 / Gamma)` on the encoded position, then Cycles and
Phase repeat it as in GradientMap. A strip on Ramp gives the color at t, its alpha too. With no strip, the lerp from
ColorA to ColorB runs on encoded colors and decodes at the end, and the alpha is the lerp of the two alphas at
`n ^ 2.2`, with n the repeated position, as on the old node. The old spectral lerp (GradientType Spectral) is a strip that the patch bakes. A row names only the pins that it sets. The
other pins keep their defaults. g is the Gamma of the old node.

| Preset | Pins | What differs |
|---|---|---|
| Gradient | Kind Linear. Orientation Horizontal when isHorizontal, else Vertical. Gamma `2.2 / g` (1 at the old default 2.2). ColorA From, ColorB To. GradientType Spectral: Ramp the strip baked with the spectral lerp from From to To | The lerp on encoded colors replaces the lerp on linear colors after a pow 2.2, so the ramp is even for every pair of colors. The position is clamped before the pow: the old pow of a negative position gave a black NaN band outside the ramp. The turn of Transform keeps the composition aspect: the old Transform turned with no aspect, so a turn sheared a wide picture |
| AddonHalo | Kind Radial. Radius OuterRadius. Gamma `2.2 * (1 - g) / g` (2.2 at the old default 0.5). ColorA HaloColor, ColorB BackgroundColor. HaloType Smooth, InnerRadius above 0 or GradientType Spectral: Ramp the strip baked from HaloColor to BackgroundColor with the smoothstep, HaloColor up to InnerRadius / OuterRadius, or the spectral lerp | The aspect comes from `CompositionResolution` in place of `ViewSize`, so the halo is round and the same on every tile. Center and Transform move it. With a strip, Gamma acts before the smoothstep in place of after: the same at Gamma 1 |
| AddonHalo_Gradient | Kind Radial. Radius OuterRadius. Gamma as AddonHalo. Ramp the strip baked from HaloColor to BackgroundColor along the curve of the red channel of GradientTexture at the row GradientY, with HaloColor up to InnerRadius / OuterRadius and the spectral lerp for GradientType Spectral, as AddonHalo | One read of the strip gives the color in place of a read of a curve and a lerp of two colors. Gamma acts before the curve in place of after: the same at Gamma 1. The old node had no Transform |

### Rectangle

Rectangle draws a shape around Center with the width and the height Size, turned by Rotation, all in composition
heights. Sides 4 is a rectangle, and Roundness is its corner radius as a part of the half of the shorter side. Sides 3
and more is a polygon, Roundness 1 makes it round. Below 3 it is an ellipse. Softness is the width of the glow outside
the edge, and Falloff is the curve of the glow: a pow on the coverage. The coverage is light, so the glow mixes ColorA
(outside) and ColorB (inside) in linear light, the alpha too. The glow of a polygon and of an ellipse is exact only when
Size is square. A row names only the pins that it sets. The other pins keep their defaults. a is the aspect `R.x / R.y`.

| Preset | Pins | What differs |
|---|---|---|
| Rectangle_Glow | Size `(Size.x * a, Size.y)` of the old node. Roundness `2 * Round / min(Size.x, Size.y)`. Softness `EdgeWidth / 8`. Falloff `2 ^ Gamma`. ColorA BackgroundColor, ColorB RectangleColor | The shape and the glow are in composition heights in place of the UV of the texture, so the glow has the same width on every side on any composition. The coverage stays in 0 to 1: the old values outside it extrapolated the colors when ClipColor was off. No `fwidth`, so the tiles need no 2^L alignment. GradientType Spectral has no pin |

### Blend

A mixer has two mix pins. Fader mixes input A (Fader 0) and input B (Fader 1) in the core. Mix and Blend Mode of the
base then put the result over input A, as on every filter: at the defaults they show the result. Blend blends B over A
with Mix Mode, and Mix Compute Alpha composites the alpha source over. Fader is the coverage of B. A row names only the
pins that it sets. The other pins keep their defaults.

| Preset | Pins | What differs |
|---|---|---|
| Blend | Mix Mode: Type of the old node. Mix Compute Alpha: ComputeAlpha of the old node | The compositing has the missing `as / ar` factor, so a half transparent B is not too bright. The pivot and component modes run on encoded values, so mid grey is neutral. Divide, ColorDodge, GeometricMean and AdditiveSubstractive give no NaN, and B with no coverage gives the exact A. GrainMerge is `c0 + c1 - 0.5` in place of the old `c0 - c1 - 0.5`. With Compute Alpha off, the old node returned the raw result of the mode |

### Wipe

Wipe gives each pixel a mask m from 0 to 1 and returns `lerp(A, B, m)`, the alpha too. An edge travels over the pixels
as Fader goes from 0 to 1: Fader 0 gives m 0 at every pixel, Fader 1 gives m 1. Kind Linear moves a straight edge along
Angle across the composition. Kind Blind cuts the composition into Count stripes along Angle, and the edge moves in all
stripes at the same time. Kind Circle grows a circle from Center until it covers the farthest corner. Kind Dissolve
compares the hash of the integer composition texel with Fader, Kind Mask the value of Mask. Softness is the width of
the edge: in composition heights for Linear, Blind and Circle, in mask values for Dissolve and Mask. Invert turns the
travel end to end. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What differs |
|---|---|---|
| Blind | Kind Blind. Count: LineAmount of the old node. Angle 0, or -0.25 when Horizontal. Softness 0 | The stripes are across the composition in place of the tile, so they continue over the tiles. Softness gives a soft edge. Count is a whole number, so a fraction of LineAmount is lost. LineAmount 0 showed B everywhere: Kind Mask with Mask 0 gives it |
| Circle_Reveal | Kind Circle. Softness `2 * Fuzzy` | The circle is round on any composition and reaches the farthest corner from any Center. Fuzzy 0, the old default, divided by zero. The edge is a smoothstep in place of the old linear edge. One circle covers the composition in place of one circle per tile |
| Dissolve | Kind Mask. Mask: Noise of the old node. Softness 0 | Fader 1 gives B at every pixel without the old 0.99 scale. Kind Dissolve gives a white noise from the hash of the composition texel with no Mask input, the same on every tile |

### WipeRadial

WipeRadial reads A and B at a position that moves around Center, in composition heights: 0 is the composition center and
y points up. The rings move the read along the radius by `Amplitude * cos(2 pi (Frequency * r - Speed * Fader))`, with r
the distance to Center. The bands turn the read by `Twist * sin(2 pi * Bands * r)` cycles. A takes the move with the
weight Fader, B with the weight Fader - 1, so the rings and the turn run on through the change and each input is in place
at its own end. Kind Fade lerps A and B by Fader. Kind Circle lerps them by the circle of Wipe, with Softness and Invert.
Fader 0 gives the exact A, Fader 1 the exact B. The read clamps at the edge of the input. A row names only the pins that
it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What differs |
|---|---|---|
| Ripple | Center `(a * Center.x, -Center.y)` of the old node. Frequency `Frequency / (2 pi)` (3.18 at the old default). Speed `Speed / (2 pi)` (1.59). Amplitude: the Amplitude of the old node | The rings are round in composition heights and continue over the tiles: the old node measured in tile texture units, so the rings were ellipses on a wide image. B moves inward while it settles, so the rings run on through the change: the old B moved outward. The pixel at Center gives no NaN |
| BandedSwirl | Amplitude 0. Twist `-Twist / (2 pi)` (-0.08 at the old default). Bands `Frequency / (2 pi)` (2.39) | The bands are round and the turn keeps the composition aspect: the old node turned in tile texture units. The old swirl turned the other way, so Twist takes the minus sign. Center is a pin: the old center was fixed. The pixel at Center gives no NaN |

### WipeChromatic

WipeChromatic cuts the composition into hexagons of Size composition texels, centered on the composition center. Each
cell magnifies about its center: the read moves from the pixel toward the cell center by `L * (1 - 1 / (1 + z))`, with L
the pixel seen from the cell center and z the zoom. A takes the zoom `Zoom * Fader`, B the zoom `Zoom * (1 - Fader)`, so
each input is in place at its own end. A zoom of 0 and below gives no magnification. Red reads at `1 - Chromatic` times
the zoom, blue at `1 + Chromatic` times the zoom, green and the alpha at the zoom: six reads. A and B mix by Fader, the
alpha too. The read clamps at the edge of the input. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What differs |
|---|---|---|
| FlyEye | Size `2 pi / Zoom * R.y` of the old node (0.21 R.y at its default). Zoom `20 * Size` of the old node (1 at its default 0.05): the old Size was the move of the read. Chromatic: the ColorSeparation of the old node | Hexagon cells magnify in place of a sine offset in tile texture units, so the cells keep their shape on any composition and continue over the tiles. B splits its channels as A does. The alpha of A and B is mixed: the old node set the alpha to 1 |

### WipeDrip

WipeDrip moves the edge of Wipe Linear along Angle, in cycles counterclockwise with y up: -0.25 drips down. A value
noise of the position across the wipe lags the edge by 0 to Noise composition heights, with NoiseScale cells per
composition height and Seed. The noise hashes the integer cell corners, so it is the same on every machine. Softness is
the width of the edge in composition heights, and Invert turns the travel end to end. Stretch pulls A ahead of the edge
toward it: a pixel at the distance d ahead of the edge reads A at `min(d, Stretch * Fader)` back toward the edge. So the
first part ahead of the edge shows the color at the edge, and the rest moves with the edge. A is read once. Fader 0 gives
the exact A, Fader 1 the exact B. The read clamps at the edge of the input. A row names only the pins that it sets. The
other pins keep their defaults.

| Preset | Pins | What differs |
|---|---|---|
| DropFade | Angle 0.25, or -0.25 when Up. Noise 0.5. NoiseScale: the DistortAmount of the old node. Softness 0. Stretch 1 | The noise is the hash of the composition position: the old node read its noise from the colors of Texture1, so B also set the drip. B is B. The old node cut A at the border and showed B where A was black; here the edge shows B, and A stretches from the edge. The edge continues over the tiles. The old crossfade by Fader over the whole picture is gone. RandomSeed of the old node has no match: Seed gives another pattern |
| Leaking | Softness 0.3. Stretch `5 * Amount` of the old node | Close, not the same: a broad soft edge in place of the plain fade by Fader. The drip comes from the noise of the edge, not from a texture on a third input, so no Texture2 is needed |

### ShiftRGB

ShiftRGB reads red at the offset `Shift * ChannelFactors.r` along Angle, green at `Shift * ChannelFactors.g` and blue at
`Shift * ChannelFactors.b`, in composition heights. Angle is in cycles, counterclockwise with y up: 0 points right. Hue
turns the hue of each read before the split and turns the split color back after it, on encoded values, so the split
moves other colors than red, green and blue. The alpha of the result is the alpha of the input. The read clamps at the
edge of the input. At the defaults, Shift 0, the node gives the exact input. A row names only the pins that it sets.
The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ShiftRGB | Shift `0.1 * Shift * a` of the old node for a horizontal split (0.018 at the old default on 16:9), `0.1 * Shift` for a vertical one. Angle `Direction - 0.25` of the old node (0 at the old default). Hue: the Hue of the old node (0.1) | One Shift in composition heights moves x and y alike: the old offset was a part of the width in x and of the height in y, so the split changed with the direction on a wide composition. The hue turn runs on encoded values in place of linear values |

### BubbleNoise

BubbleNoise sums Octaves octaves of `abs(2n - 1)` of the gradient noise n at the position of Fbm, with Lacunarity and
Gain, and divides the sum by the sum of the amplitudes: 0 on the creases, where the noise crosses 0.5, and higher inside
the bubbles. With Softness above 0, four more taps Softness composition texels away in x and y average with the pixel,
so the creases are soft; Softness 0 reads one tap. Contrast and Bias are as in Noise. Their defaults, 2 and 0.5, give
two times the sum, so the middle of a bubble comes near 1. The lerp from ColorA (the creases) to ColorB (the bubbles)
runs on encoded colors and decodes at the end. A row names only the pins that it sets. The other pins keep their
defaults. c is the Contrast of the old node.

| Preset | Pins | What differs |
|---|---|---|
| BubbleNoise | Scale: Frequency of the old node (3.5). Time `0.35 * Time` of the old node. Contrast 3.33. Bias `c / 2 + (3.33 - 1) / 2` (1.24 at the old default). ColorA BackgroundColor, ColorB BubbleColor | The cells are square in composition heights: the old node had Frequency cells per composition width and per composition height. The value is clamped to 0 to 1 and the lerp runs on encoded colors: the old lerp ran on linear colors with a value up to about 2, so the bubbles extrapolated past BubbleColor. The integer hash replaces the permutation of the old noise. Softness sets the tap distance, and 0 makes the node five times cheaper. The old octave amplitude was 2.2, the new one 1.155: Contrast 3.33 gives the old range, and Bias `c / 2 + (Contrast - 1) / 2` keeps the old level at any Contrast. The old file wrote with `[DontConvertToSRgbOnWrite]`, and the new file does not: a live check shows whether this changed the old output |

### Liquish

Liquish reads the position `cuv * aspect * Scale + Offset`: Scale cells per composition height, square cells on any
composition. A fractal noise f is four octaves of the square of a value noise. Two fractal noises q warp the position of
two more, r, and r warps the position of f, so the pattern flows; Time moves r by 0.15 and 0.126 cells per unit. The
colors are levels: ColorA goes to ColorB where f is high, to ColorB where q is long and to ColorC where r.x is high,
three lerps on encoded colors, the alpha too. The shade is light: `0.2 f^3 + 0.6 f^2 + 0.5 f`, clamped to 0 to 1,
multiplies the linear color, and Shade 0 turns it off. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What differs |
|---|---|---|
| Liquish | Scale: Scale.y of the old node (5). Time, ColorA, ColorB and ColorC of the old node | The cells are square in composition heights: the old node had Scale cells per composition width in x, so the pattern stretched on a wide composition. The integer hash replaces the sine hash, so the pattern is the same on every machine. The colors lerp on encoded values. The old `atan` of the color is gone: it dimmed white to 0.785, so set a darker color for the old look. The shade is clamped to 1 |

### Checkerboard

Checkerboard cuts the composition into cells of Size composition texels wide and `Size * RowHeight` high. Four cells
meet at the composition center, so the board is the same on every machine. The cells of the same parity in x and y have
ColorA, the others ColorB. Softness is the width of the soft edge in composition texels: the step is blurred with a box
of that width, and the two colors mix in linear light, the alpha too. The defaults give square cells of 64 texels. A row
names only the pins that it sets. The other pins keep their defaults. R is `CompositionResolution`.

| Preset | Pins | What differs |
|---|---|---|
| Checkerboard | Size `R.x / CellCount.x` of the old node (240 at the old default on 1920 by 1080). RowHeight `(R.y / CellCount.y) / Size` (0.5625). Softness 0. ColorA Black, ColorB White | The cells have a size in composition texels, so the default cells are square on any composition: the old CellCount gave cells 1.78 times wider than high on 16:9. Softness gives an antialiased edge, also with a turn of Transform. Four cells meet at the composition center: at an odd CellCount the board moves by half a cell. The turn of Transform keeps the composition aspect: the old Transform turned with no aspect, so a turn sheared a wide picture |

### LEDPanel

LEDPanel cuts the composition into square cells of Size composition texels, from a texel corner next to the
composition center. A cell holds three sub pixel columns. Stagger moves every second cell column and each sub pixel
column of a cell up by a part of a cell: sub pixel k moves by `k * Stagger`, plus Stagger on an odd column. Each sub
pixel shows the input read at the texel center of the middle of its lit area. A mask darkens the border of each sub
pixel: MaskBorder sets its width on the encoded luma of the cell, so a bright cell has a narrow border, and
MaskIntensity its strength. The mask is light and multiplies the linear color, never below 0. The alpha of the result
is the alpha of the cell. At the defaults, Size 1 and Stagger 0, the node gives the exact input. A file cannot change the
default Mix of the base, so the exact input comes from Size 1 and not from Mix 0. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| LEDPanel | Size: PixelSize of the old node (8). Stagger: MaskStagger of the old node (0.5). MaskBorder 0.9 and MaskIntensity 1.25, as the old defaults | The read is at the center of the lit sub pixel, at a texel center: the old read was at a corner of the moved grid with a linear sampler, so the picture moved half a cell and bled across cells. The old `+ 0.005` on every channel is gone, so black stays black and the alpha stays the alpha of the cell. The mask stays at 0 and above: the old MaskIntensity 1.25 gave negative colors on the border. The grid starts next to the composition center in place of the composition origin, so it can move by half a cell |

### GradientMesh

GradientMesh mixes four corner colors over the composition: ColorA top left, ColorB top right, ColorC bottom left,
ColorD bottom right. The shape works in parts of the composition, so the four colors fill the frame on any aspect. A
slow gradient noise of `Time * TwistSpeed` and of x times y turns the shape around the composition center with the
composition aspect, by up to Twist cycles each way. Two sine waves of height Wave bend it, and Time moves them by 2
radians per unit. Interpolation Perceptual lerps the encoded colors and decodes at the end; Spectral mixes the linear
colors as paints (Kubelka-Munk). The alpha is the lerp of the four alphas. The defaults give the look of the old node.
A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What differs |
|---|---|---|
| Gradient_Mesh | TwistSpeed: RotationSpeed of the old node (0.1). ColorA Color2, ColorB Color1, ColorC Color4, ColorD Color3 of the old node. Interpolation: GradientType of the old node | The RGBA type lerps the encoded colors in place of the linear colors, so the middle of two colors is not too bright. The integer hash replaces the float hash of the twist noise, so the twist is the same on every machine, and Seed gives another twist. The alpha of the colors is used: the old alpha was 1. The unused Color pin is gone |

### WhiteNoise

WhiteNoise gives each grain of Size composition texels one value from the integer hash of the grain, the whole unit of
Time and Seed. Over each unit of Time the value fades to the value of the next unit: Morph is the part of the unit that
fades, 1 fades all the time, 0 steps at each whole unit as Kind White of Noise. The fade is divided by its spread, so
the contrast stays the same in the middle of a fade. Contrast, Bias and the colors are as in Noise. A row names only the
pins that it sets. The other pins keep their defaults. Z, MB and FB are the Z, MorphBalance and FrequencyBalance of the
old node.

| Preset | Pins | What differs |
|---|---|---|
| MyNoise | Time `Z * 2 ^ (5 * MB)` (32 Z at the old default). Contrast `2 ^ (3 * FB)` (1 at the old default). Seed: RandomSeed of the old node | The value goes from 0 to 1 between ColorA and ColorB: the old value went from -1 to 1 in every channel and in the alpha, so half the pixels were black and transparent. The integer hash of the composition texel replaces a sine hash of the position, so the grain is the same on every machine and on every tile. The contrast stays the same through the fade: the old lerp of two values lost contrast in the middle. The Amplitude pin of the old node did nothing and is gone |

### PhotoFilm

PhotoFilm takes the Rec.709 luma g of the encoded color. The tint goes from ColorA to ColorB as g goes from 0 to 0.8,
and to white as g squared. The tinted grey is `g * 2 ^ Brightness * tint`. The color of the input, each channel minus
g, comes back as `sign(d) * pow(abs(d) * Chroma, 2 ^ ChromaGamma)`, and the result takes the exponent `2 ^ Gamma`. Every
step is a level, so it runs on the encoded color and decodes at the end. White colors, Brightness 0, Chroma 1,
ChromaGamma 0 and Gamma 0 give the exact input. The alpha of the input passes through. A row names only the pins that
it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| PhotoFilm | ColorA and ColorB: the ColorA and ColorB of the old node. Brightness 0.1. Chroma `1.414 * SrcRgbAmount` of the old node (1.414). ChromaGamma: SrcRgbGamma of the old node (1). Gamma 0.1 | The luma, the tint and the curves run on the encoded color in place of the linear color, so the tint changes at the mid grey the user sees. The white blend stops at white for a luma above 1: the old lerp extrapolated past white. A negative channel before the gamma gives 0 in place of NaN. The defaults give the exact input: the old defaults changed the picture |

### SiftHSV

SiftHSV measures the distance of the HSV of the encoded color to the HSV of Key Color. The hue distance wraps. Each
distance gives `1 - smoothstep(0, range, d)`, and the match m is the product of the three. The matching pixels take Match
Texture (Input 2), or Match Color when nothing is connected, by Match Amount. The other pixels take Other Texture
(Input 3), or Other Color, by Other Amount. The two results mix by m in linear light. The amounts 0 give the exact input.
The alpha of the input passes through. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| SiftHSV | Key Color: ReferenceColor of the old node. Hue Range, Saturation Range and Value Range: HueTol, SatTol and ValTol of the old node. Match Color: the sRGB encode of ReplaceMatchRefColor. Other Color: the sRGB encode of ReplaceNONmatchRefColor. A texture on Input 2 or Input 3 for SwitchMatchColTex or SwitchNONmatchColTex. Match Amount 1, Other Amount 1 | One Key Color for both sides: the old node matched the match side to ReferenceColor and the other side to RefCol, so a pixel could be in both or in none. The hue distance wraps, so a red near 0 matches a red near 1. The match runs on the encoded HSV in place of the linear HSV. The alpha of the input passes through: the old alpha was the alpha of the replacements. The old replacement colors were raw values, shown as their sRGB encode. NONMatch of the old node has no pin |

### BackgroundSubtraction

BackgroundSubtraction measures the length of the difference of the encoded color and the encoded Background (Input 2),
read at the same place. The matte is `smoothstep(Threshold, Threshold + Softness, d)`, then Invert, and the alpha of the
result is the matte times the alpha of the input. The color passes through. Nothing on Input 2 gives the exact input. A
row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| BackgroundSubtraction | The background on Input 2. Threshold and Softness of the old node (0.05 and 0.05). Invert 1 for the old Invert true | The distance runs on the encoded colors in place of the linear colors, so Threshold is the same step in the dark tones and in the light tones. The matte multiplies the alpha of the input in place of a new alpha |

### ColorWaveShaper

ColorWaveShaper takes the encoded color, or its Rec.709 luma by Grayscale, and the alpha, and computes
`x * Frequency + Phase` per channel. Curve gives the result: Linear x, Inverse `1 - x`, Triangle `1 - 2 * abs(frac(x) - 0.5)`,
Sine `0.5 + 0.5 * cos(2 pi x)`, Square 1 where the wrap of x is 0.5 or more, Sawtooth the wrap of x. The wrap is frac, but a
whole number above 0 gives 1. The result decodes at the end, a negative channel as 0. Shape Alpha 1 shapes the alpha too.
The defaults, Curve Linear, Frequency 1 and Phase 0, give the exact input. A row names only the pins that it sets. The other
pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ColorWaveShaper | Curve: the type of the old node, Rectangle is Square and Frac is Sawtooth. Frequency and Phase of the old node. Grayscale 1 for the old Grayscale true. Shape Alpha 1 for the old Alpha true | The curves run on the encoded color in place of the linear color, so a wave has the same width in the dark tones and in the light tones. The wrap keeps white at 1 without the old factor 254 / 255, which moved every edge of Square and Sawtooth. Linear keeps the alpha unless Shape Alpha is 1: the old Linear always changed it. The luma is Rec.709 on the encoded color |

### Lomograph

Lomograph runs four steps Iterations times on the encoded color: Color moves blue to yellow, the vignette darkens from
Vignette Start outward by Vignette Amount and lightens the middle by Vignette Dodge, Contrast bends an S curve, and Level
darkens below 0.5 and lightens above it. Then Kind picks a film curve per channel, by the strength Effect. The curves are
the fitted curves of the old node, which ran on encoded values too. The vignette reads the distance from the composition
center in composition widths, so it is the same on every tile. The defaults, Color 0.5, Contrast 0, Level 0.5, Vignette
Amount 0, Vignette Dodge 0 and Effect 0, give the exact input. The alpha of the input passes through. A row names only
the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Lomograph | Kind: the Type of the old node. Effect, Color, Contrast, Level, Vignette Start, Vignette Amount, Vignette Dodge and Iterations: the values of the old node | The old VL node has its own defaults (Effect 1), not the defaults of the old file, so each pin takes the value of the old node. The vignette is centered on the composition in place of the tile. BlackWhite and the pre mix of E6C41 follow Effect: the old node applied them at full strength. A negative channel decodes as 0, and tanh takes a clamped value, so no pixel gives NaN |

### ColorEncoderLUTZ

ColorEncoderLUTZ reads the lookup table on Input 2: Size slices side by side, Size by Size texels each, from the top
left corner of the texture. Red runs along x and green along y in a slice, blue from slice to slice. The index is the
encoded color, clamped to 0 to 1, because a table maps a level. Two reads at the texel centers of two neighbour slices
lerp by the blue between them. The table is a picture: load it as an sRGB texture, or as a float texture with linear
values, so the read gives linear colors. The table is not a tile, so it has no space pin. Nothing on Input 2 gives the
exact input. The alpha of the input passes through. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ColorEncoder_LUTZ | The table on Input 2. Size: the Size of the old node (32) | The texel positions come from the size of the table texture in place of the size of the output, so the table works at any output size and on a tile. The index is the encoded color: the old index was the linear color on a float input. Blue 1 reads the last slice at the full weight in place of a lerp toward a slice outside the table |

### Scanline

Scanline takes the position in composition heights from the top left corner of the composition and gives each channel
the mask `max(cos(2 pi (f.x * p.x + s.x)) * cos(2 pi (f.y * p.y + s.y)), 0)`, with f the Frequency and s the shift of
the channel.
Frequency x gives vertical lines, Frequency y horizontal lines, and 0 gives no line on that axis. The mask is light: it
multiplies the linear color, times Brightness, and Amount lerps from the input to the lit color. Amount 0 gives the
exact input. The alpha of the input passes through. A row names only the pins that it sets. The other pins keep their
defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Scanline | Amount 1. Brightness: the Brightness of the old node. Frequency `(100 * Amount.y / (2 pi a), 100 * Amount.x / (2 pi))` of the old node ((8.95, 15.9) at the old default on 16:9). Red Shift `(RedShift.y / (2 pi) - 0.25, RedShift.x / (2 pi) - 0.25)` of the old node, and the same for green and blue | The mask stays at 0 and above: the old sine went negative and gave negative colors on a float output. A Frequency of 0 gives no line on that axis in place of black. One Frequency in composition heights gives square cells on any composition, and the lines continue over the tiles in place of starting again on each tile. The alpha passes through: the old node also multiplied the alpha, and its Alpha Shift has no pin |

### HatchFromTexture

HatchFromTexture reads the hatch texture on Input 2 at the composition texel divided by Size, wrapped with frac, so the
pattern repeats every Size composition texels from the composition origin. The tone is the Rec.709 luma of the encoded
color times Brightness, in three bands: the dark tones lerp from the blue strokes to the green strokes, the middle tones
from green to red, the light tones from red to no stroke. The result is `(1 - stroke) * Color`, and Amount lerps from the
input to it. The hatch is a pattern, not a tile, so it has no space pin. Amount 0 or nothing on Input 2 gives the exact
input. The alpha of the input passes through. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Hatch_FromTexture | The hatch texture on Input 2. Amount 1. Color: the sRGB encode of the Color of the old node (0.735 for 0.5). Brightness of the old node. Size `2 / Scale` of the old node (8) | The tone is the Rec.709 luma of the encoded color: the old tone was `dot(col, 0.33)` with the alpha in it. The light tones stop at the paper color: the old band extrapolated past it up to 4.5 times the color. The input is read with a clamp sampler, and the hatch repeats on the composition position in place of a Repeat sampler on the tile. The alpha passes through: the old node multiplied it by the alpha of Color. The old Color was a raw value, shown as its sRGB encode |

### ToneMappingDrago

ToneMappingDrago maps the Rec.709 luminance l of the linear color with
`log10(1 + l) / log10(1 + w) / log10(2 + 8 * (l / w) ^ (log10(b) / log10(0.5)))`, with w the White Level and b the Bias,
and scales the color by the ratio of the two luminances, so it keeps its hue. Exposure, Key Value, Average Luminance,
Saturation and Max Value are as in ToneMapping, and the old pins map to them as there. The result is a display value,
kept linear. Amount 0 gives the exact input. The alpha of the input passes through. A row names only the pins that it
sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ToneMapping_Logarithmic_Drago | Amount 1. White Level 1 and Bias 0.85, the defaults | The bias term is the power of Drago: the old code multiplied by `log10(b) / log10(0.5)` in place of the power. The luminance uses the Rec.709 weights of the linear color in place of the Rec.601 weights. The old defaults White Level 0 and Bias 0 divided by zero and took the log of 0, and Luminance Saturation 0 gave grey. The average luminance is a pin |

### ToneMappingFilmicU2

ToneMappingFilmicU2 maps each channel x of the linear color with the curve of John Hable,
`(x (A x + C B) + D E) / (x (A x + B) + D F) - E / F`, and divides it by the curve at Linear White, so Linear White
maps to 1. A to F are Shoulder Strength, Linear Strength, Linear Angle, Toe Strength, Toe Numerator and Toe Denominator.
The pins default to the values of Hable. Exposure, Key Value, Average Luminance and Max Value are as in
ToneMappingChannel, and the old pins map to them as there. The result is a display value, kept linear. Amount 0 gives
the exact input. The alpha of the input passes through. A row names only the pins that it sets. The other pins keep
their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ToneMapping_Filmic_U2 | Amount 1. Exposure: the Exposure of the old node, 1 for the exposure bias 2 of Hable. A to F and Linear White of the old node, or the defaults | The defaults are the values of Hable: the old pins had no default, so every curve value was 0 and the curve divided 0 by 0. Each denominator is kept above 0. The average luminance is a pin |

### MapColor2D

MapColor2D takes two values of the encoded color, each from 0 to 1, and reads the map on Input 2 at
`lerp(Start, End, values)`. HueSaturation, HueValue and SaturationValue read the HSV of the encoded color. Tone puts
the hue on a circle around the middle of the map: `0.5 + 0.5 * (cos(2 pi h), sin(2 pi h))`. RedBlue reads
`0.5 + 0.5 * (r - g, b - g)`, so grey reads the middle of the map. Soften is a mip level of the map from 0 to 1, 1 is the
last level: the map needs mips for a value above 0. The map is a picture: load it as an sRGB texture, or as a float
texture with linear values. The map is not a tile, so it has no space pin. The alpha is the alpha of the map times the
alpha of the input. Nothing on Input 2 gives the exact input. A row names only the pins that it sets. The other pins keep
their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| MapColor 2D | The map on Input 2 of the old node. Mode by the Type of the old node: HueSaturation 4, HueValue 5, SaturationValue 6, Tone 7, RedBlue 8. Start: the Start of the old node. End: Start + End of the old node. Soften: MapSmooth of the old node | End is the place of the values (1, 1): the old End was a size added to Start. Tone and RedBlue go from 0 to 1 around the middle of the map: the old values went from -1 to 1, so three quarters of the place fell outside the map. The values come from the encoded color in place of the linear color. Soften is a part of the mip chain of the map in place of a level from the size of the view |

### ConvertColorSpace

ConvertColorSpace changes how the RGB values are stored. Mode Decode reads the input as encoded values and gives linear
values: `pow(c, Gamma)` or the exact sRGB decode. Mode Encode gives encoded values: `pow(c, 1 / Gamma)` or the exact
sRGB encode. Curve picks the Gamma pin or the sRGB curve. An encoded result needs a float output texture: an sRGB
texture encodes it again. A negative channel converts as 0. The defaults, Curve Gamma and Gamma 1, give the exact input.
The alpha of the input passes through. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ConvertColorSpace | By the type of the old node. GammaToLinear: Mode Decode, Curve Gamma, Gamma: the Gamma of the old node. SRgbToLinear and SRgbToLinearPrecise: Mode Decode, Curve SRgb. LinearToGamma: Mode Encode, Curve Gamma, Gamma: the Gamma of the old node. LinearToSRgb and LinearToSRgbPrecise: Mode Encode, Curve SRgb | GammaToLinear decodes with `pow(c, Gamma)` and LinearToGamma encodes with `pow(c, 1 / Gamma)`: the old code swapped the two powers, so each mode did the opposite of its name. The fast sRGB curves give the exact curve, which costs little more. The node sets no output format: the old node forced a 16 bit float output, so the patch sets a float output for an encoded result. A negative channel gives 0 in place of NaN |

### Lego

Lego cuts the composition into square bricks of Size composition texels, from a texel corner next to the composition
center. Each brick shows the input read at the texel center of its center. Levels cuts each channel of the encoded color
into that number of levels, and HueJitter turns the hue of each brick by up to HueJitter cycles, from the integer hash of
the brick. The stud is a ring at half the brick radius: Light, a direction with y up, brightens the side it points to and
darkens the other side. MaskBorder darkens the edge of the brick to 8/9 of its color. The stud and the border are light
and multiply the linear color, never below 0. The alpha of the result is the alpha of the brick. At the defaults, Size 1,
Levels 256 and HueJitter 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep
their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Lego | Size: PixelSize of the old node (24). Levels: ColorNum of the old node (16). Light (LightPosition.x, -LightPosition.y) of the old node, for the same lit side. MaskBorder: MaskBorder of the old node (1.5). HueJitter 0.02 | The read is at the texel center of the brick center: the old read was at the brick corner with a linear sampler, so the picture moved half a brick. The levels and the hue turn run on the encoded color. The center of the brick keeps its color: the old border darkened the whole brick to 0.9. The hue jitter comes from the integer hash of the brick, so it is the same on every machine. The grid starts next to the composition center in place of the tile origin |

### CRT

CRT shows the input as emulated pixels of Size composition texels, from a texel corner next to the composition center.
Each pixel mixes five taps on its line and three taps on the line above and below. A tap at the distance d along x, in
emulated pixels, weighs `exp2(-PixelSharpness * d * d)`, and a line at the distance d weighs
`exp2(-LineSharpness * d * d)`. Between two lines the line weights sum to less than 1, so the gap is dark; the sum never
brightens. The shadow mask is a stripe of two composition texels per channel: the lit channel takes MaskLight, the other
two MaskDark. Warp curves the screen: x reads `x * (1 + y * y * Warp.x)` and y reads `y * (1 + x * x * Warp.y)`, with x
and y from -1 to 1 across the composition. The read clamps at the edge of the input. The spread and the mask are light
and multiply the linear color. Size 1 and below reads the input once. At the defaults, Size 1, MaskDark 1, MaskLight 1
and Warp 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| CRT | Size `R.y / Resolution.y` of the old node (one Resolution for both axes). PixelSharpness 3 and LineSharpness 8, the values of the original shader by Timothy Lottes (`-HardPix` and `-HardScan` of the old node). MaskDark 0.5 and MaskLight 1.5, as the old defaults. Warp: Warp of the old node (0.1, 0.1) | The emulated pixel is square in composition texels and read at its texel center: the old read was at the corner of the pixel. The old defaults HardPix 0 and HardScan 0 gave a flat box and three times the light: the line weights no longer brighten. The mask is in composition texels: the old mask divided the position by the size of the view, so it gave one red tint over the whole picture. The alpha is the mean of the lines, not darkened by the gaps |

### Mirror

Mirror draws a line through Center, in composition heights: 0 is the composition center and y points up, as the
Transform. Angle is the direction from the line to the side that stays, counterclockwise in cycles: 0 keeps the right
side, 0.25 the top, 0.5 the left, 0.75 the bottom. A pixel on the other side reads at `d - 2 * Amount * dot(d, n) * n`,
with d its position from Center and n the direction of Angle: at Amount 1 it reads its mirror image, at 0.5 the mirror
line. The read clamps at the edge of the input. At the default, Amount 0, the node gives the exact input. A row names
only the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Mirror | Amount 1. Horizontal: Center `((Border - 0.5) * a, 0)` of the old node, Angle 0 with SwitchSides on, 0.5 with SwitchSides off. Vertical: Center `(0, 0.5 - Border)`, Angle 0.75 with SwitchSides on, 0.25 with SwitchSides off | The line is on the composition: the old node mirrored each tile on its own. The line can turn to any Angle. The read clamps: the old sampler could wrap a mirror image that reached past the edge |

### Kaleidoscope

Kaleidoscope takes the position of the pixel from Center, in composition heights: 0 is the composition center and y
points up, as the Transform. Rotation turns the mirrors counterclockwise, in cycles, and Zoom scales the read by
`2 ^ -Zoom`. The position turns into the wedge that points down from Center, as on the old node, one of Count wedges,
and mirrors across the middle of the wedge. Each of the Iterations folds after the first scales the position by
`2 ^ -IterationZoom` about Center and mirrors the part beyond FoldRadius composition heights back into the wedge. CellRotation turns the picture in the
wedge, CellScale scales it, and CellOffset is the place of the input it shows, in composition heights from the
composition center. Past the edge of the input the Tile Sampler pin decides: Linear Clamp stretches the edge, Mirror
repeats the input as the old node did, on one machine. The map on Input 2 is a picture: its encoded red adds `MapFactors.x * red` to CellRotation and
`MapFactors.y * red` to Zoom, and its red and green add `(red, green) * MapFactors.zw` to CellOffset. Amount moves the
read from the pixel to the folded position. At the default, Amount 0, the node gives the exact input. A row names only
the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Kaleidoscope | Amount 1. Count: Divisions of the old node (3). Center `(-a * Center.x, Center.y)` of the old node. Rotation and CellRotation: minus the values of the old node. Zoom `1 - 5 * Zoom` of the old node (-1.5 at its default). Iterations: Iterations of the old node. IterationZoom `-0.1 * IterationZoom` of the old node. FoldRadius `0.5 * a`. CellOffset `(a * CS.x * (2 * co.x - 1), CS.y * (1 - 2 * co.y))`, with co the CellOffset and CS the CellScale of the old node: `(-a, 1)` at its defaults, the picture turned half a turn through the mirror. CellScale: CellScale of the old node. MapFactors `(-3 * ControlFactor.x, -ControlFactor.y, 2 * a * ControlFactor.z, -2 * ControlFactor.w)` of the old node | The wedges are round in composition heights: the old Aspect off stretched them with the view. The iterations scale about Center: the old loop scaled about a point off the center, so it folded off center at an IterationZoom other than 0. At IterationZoom 0 the old loop folded beyond half a composition width, that is FoldRadius `0.5 * a`. The map is read once at level 0 as an encoded picture, in place of a mip 1 in linear values, and an unconnected map changes nothing. The mirror is done in the position math: the old mirror sampler wrapped each tile on its own |

### Tunnels

Tunnels takes the position p of the pixel from Center, with 1 at half a composition height: 0 is the composition center
and y points up, as the Transform. Angle turns the tunnel counterclockwise, in cycles. Kind Square reads along the
tunnel at `Phase + 0.5 / r`, with `r = (p.x ^ 6 + p.y ^ 6) ^ (1 / (8 * Distance))`, and around it at
`atan2(-p.y, p.x) / pi + Offset`: the input wraps clockwise, as on the old node. Kind Cylinder does the same with `r = length(p) * (1 - Distance)`. Kind Fly reads a
floor and a ceiling: x at `0.25 * p.x / abs(p.y) * Distance + Offset + 0.5`, y at `Phase + 0.25 / abs(p.y) * Distance`.
Along and around the tunnel the Tile Sampler pin decides: Linear Clamp stretches the edge of the input, Wrap repeats
it as the old node did, on one machine. The fog mixes the linear color toward FogColor by
`1 / (1 + 10 * FogDistance * (depth / Distance) ^ 2)`, with depth r, or `abs(p.y)` for Fly. Amount moves the read from
the pixel to the tunnel position, and the fog fades in with it. At the default, Amount 0, the node gives the exact
input. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Tunnels | Amount 1. Kind: Type of the old node. Square: Angle `-Rotation` of the old node, Offset: Offset of the old node, Phase `0.5 * Time`. Cylinder: Offset: Rotation of the old node, Phase `0.5 * Time`. Fly: Angle `Rotation / (2 pi)` of the old node, Offset: Offset of the old node, Phase `0.25 * Time`. Distance, FogDistance and FogColor as the old node | The tunnel is round in composition heights: the old node measured in texture units, so it was an ellipse on a wide composition. Center moves the far end. The input repeats in the position math: the old sampler had no set address mode. The far end and the horizon of Fly read a near point in place of a division by zero |

### UndistortOpenCV

UndistortOpenCV reads each pixel where the lens of the camera put it. The position in composition texels, y down as
OpenCV, goes into the normalized camera plane: `n = (position - OpticalCenter) / FocalLength`. The read is at
`n * (1 + k1 r^2 + k2 r^4 + k3 r^6)` plus the tangential terms of p1 and p2, back in texels, with `r^2 = dot(n, n)`.
PixelCenter Integer puts the center of a texel at an integer, as OpenCV: the position is the texel center minus 0.5.
Half puts it at an integer + 0.5. The calibration is in texels of an image of the composition size: for another size,
scale FocalLength and OpticalCenter by the ratio of the sizes. The read clamps at the edge of the input. At the defaults,
the coefficients 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Undistort_OpenCV | FocalLength, OpticalCenter, RadialCoefficients and TangentialCoefficients as the old node. PixelCenter Integer for CenterPixel on, Half for CenterPixel off | The calibration is in composition texels: the old node used the size of the view, so each tile undistorted itself around its own center. CenterPixel on moved the position by half a texel the wrong way and did not move it back, so even the coefficients 0 shifted the picture by half a texel: the position now goes in and back with the same shift |

### CartesianToPolar

CartesianToPolar wraps the input around Center, in composition heights: 0 is the composition center and y points up, as
the Transform. The angle reads x of the input: x from 0 to 1 is one turn counterclockwise from straight up, Repeats
times per turn. The distance d, 0 at Center and 1 at Radius, reads y: `d ^ (1 / Squeeze) * Zoom`, then
`lerp(d, d * d / sqrt(2), Lens)`. Twirl adds `(1 - smoothstep(-1, 1, d)) * Twirl` to x. Phase moves the read. x repeats
in the position math; past Radius the Tile Sampler pin decides: Linear Clamp stretches the bottom row, Wrap or Mirror
repeats the input outward on one machine. Amount moves the read
from the pixel to the polar position. At the default, Amount 0, the node gives the exact input. A row names only the pins
that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| CartesianToPolar | Amount: Interpolation of the old node (1). Center `(a * Offset.x, -Offset.y)` of the old node. Radius `0.5 / Scale` of the old node. Repeats, Squeeze, Zoom, Lens and Twirl as the old node. Phase: Tunnel of the old node | The circle is round in composition heights: the old node measured in texture units, so it was an ellipse on a wide composition. The old Clamp pin did the opposite of its name and is gone: the Tile Sampler pin decides what the read does past Radius. The repeat around the circle is done in the position math: the old repeat sampler wrapped each tile on its own |

### TransformColorChannel

TransformColorChannel reads the input four times. Each read is at a position that its own matrix moves, as the
Transform of the base: around the composition center, a unit is one composition height, and y points up. The patch
connects the plain output of a VL Transform node. Transform0, Transform1 and Transform2 give the three components of
Space: red, green and blue; hue, saturation and value; hue, saturation and lightness; cyan, magenta and yellow; or L, a
and b of Oklab. Transform3 gives the alpha, or the black in CMYK, where the alpha of the input passes through. RGB moves
the channels of the linear color. HSV, HSL and CMYK convert the encoded color, Oklab the linear color. The read clamps
at the edge of the input. At the defaults, the identity matrices, the node gives the exact input. A row names only the
pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| TransformColorChannel | Space by the type of the old node: RGBA RGB, HSVA HSV, HSLA HSL, CMYK CMYK. Transform0 to Transform3: the matrices of the old node | A matrix works in composition heights with the composition aspect: the old one worked in texture units, so a turn sheared a wide picture and a move of 1 was one width along x. HSV, HSL and CMYK convert the encoded color. Sample Mode of the base replaces the four sampler pins |

### Anaglyph

Anaglyph reads the depth from the input itself: the value DepthRead of the input at the mip level Mip, on the encoded
color. Red reads at `cuv - offset` and green and blue at `cuv + offset`, with the offset `Shift * (depth - Neutral)`
along x, in composition heights. So a depth above Neutral moves red to the right and cyan to the left. The alpha of the
result is the larger alpha of the two reads. The read clamps at the edge of the input. Mip is a level, not a fraction of
the size, so every machine reads the same level. At the default, Shift 0, the node gives the exact input. A row names
only the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Anaglyph | Shift `Boost / 256 * a` of the old node. Neutral: Distance of the old node (0.1). DepthRead Red. Mip `1 + MapBlur * log2(max R)` of the old node | The alpha is the larger alpha of the two reads: the old node added them, up to 2. The mip level is a level of the composition: the old one came from the size of the view, so two tiles read two levels. The node asks for the mips of the input: the old one asked for the mips of Texture1, which it did not read. The depth is a level, so it reads the encoded color |

### Muffy

Muffy takes the position of the pixel in composition heights from the composition center, y up, and moves the read by
`Amount * sin(2 pi (Frequency * position + Phase))` on each axis: x by a sine of x, y by a sine of y, so the picture
ripples in rings along each axis. A radial ripple around one center is Rings of Lens. Past the edge of the input the Tile
Sampler pin decides: Linear Clamp stretches the edge, Mirror repeats the input as the old node did, on one machine. At the default, Amount 0, the node
gives the exact input. A row names only the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Muffy | Amount `2 * RingAmount` of the old node (5 at its default). Frequency `(10 * RingSize.x / (2 pi a), 10 * RingSize.y / (2 pi))` of the old node (`(3.18 / a, 3.18)` at its default) | One Amount in composition heights moves x and y alike: the old move was a part of the width in x and of the height in y. The move has the same size over the whole composition: the old factor `1 + cos(uv)` made it smaller toward the right and the bottom edge. The waves start at the composition center, not at the top left corner. The mirror is done in the position math: the old mirror sampler wrapped each tile on its own |

### Droste

Droste takes the angle and the logarithm of the distance of the pixel from Center, in composition heights: 0 is the
composition center and y points up, as the Transform. The two turn by the angle that makes one turn around Center step
the zoom by Strands copies, with Periodicity copies in one turn. x of the read runs around Center, y runs along the zoom:
one input height is one copy, Scale times larger than the next copy inside it. Phase moves the copies, in copies. Past the
edge of the input the Tile Sampler pin decides: Linear Clamp stretches the edge, Mirror repeats the input as the old node
did, on one machine. Amount moves the read from the
pixel to the spiral position. At the default, Amount 0, the node gives the exact input. A row names only the pins that
it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Droste | Amount 1. Center `(a * Center.x, -Center.y)` of the old node. Scale `exp(1 / Twirl)` of the old node. Strands: Iteration.x of the old node. Periodicity: Iteration.y of the old node. Phase: Time of the old node. Sample Mode CubicBSpline | The spiral is round in composition heights: the old node measured in texture units, so it was an ellipse on a wide composition. The old defaults, Twirl 0 and Iteration (0, 0), divided by zero: the new defaults give a spiral. The mirror is done in the position math: the old mirror sampler wrapped each tile on its own |

### BlurGlow

BlurGlow reads the input at the pixel on each mip level l from 1 to Mip, with the weight `2 ^ ((l - 1) * Shape)`. A
fraction of Mip gives that part of the weight to the last level. The glow is the weighted mean of the levels times
Brightness. GlowAlpha 0 keeps the alpha of the input, 1 takes the alpha of the glow. A glow is light, so it runs on
linear values. Amount lerps from the input to the glow. At the default, Amount 0, the node gives the exact input. A glow
over the input is Blend Mode Screen or Add. A row names only the pins that it sets. The other pins keep their defaults.
L is `log2(max R)`.

| Preset | Pins | What the preset corrects |
|---|---|---|
| BlurGlow | Amount 1. Mip `1 + Radius * L` of the old node (`1 + 0.5 * L` at its default). Shape and Brightness: the values of the old node. GlowAlpha 1 when Alpha of the old node is on | The levels come from the Mip pin, not from the size of the tile, so every machine reads the same levels |

### Cartoon

Cartoon reads Samples taps on a circle of Radius composition texels around the pixel and keeps the brightest HSV value.
The value of the pixel is divided by `lerp(brightest, value, 1 - 2 * EdgeBoost)`, so a pixel next to a bright edge goes
dark. The saturation grows by `value * saturation ^ 2 * 9 ^ ColorBoost`, at most 1. The value is then multiplied by
`smoothstep(0.2, 0.8, sqrt(value ^ ShadeGamma)) ^ 2`, with the value of the pixel before the steps. The steps are levels,
so they work on the encoded color. The alpha of the input passes through. Amount lerps from the input to the cartoon. At
the default, Amount 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Cartoon | Amount 1. Radius: EdgeWidth of the old node. EdgeBoost, ColorBoost and ShadeGamma: the values of the old node | The taps are composition texels in place of tile texels. The saturation stops at 1: above 1 the old node gave negative channels. The steps work on the encoded color: the old node ran them on linear values, so the shade steps sat too dark |

### DropShadow

DropShadow reads the alpha of the input at the pixel less the shift `Offset * (cos, sin)(Angle)` in composition heights,
so the shadow moves along Angle. Samples taps on a disk of Radius composition texels blur it at the mip level Mip, with
the weight `(1 - d * d) ^ 2`, as Blur at Softness 1. The cover of the shadow is `saturate(2 ^ Extension * alpha) * Opacity`.
The input goes over the shadow with a straight alpha: the alpha is `a + s * (1 - a)`, with a the alpha of the input and s
the cover times the alpha of Color, and the color is the mean of the two colors weighted by their part of the alpha. A
shadow is light, so it runs on linear values. At the default, Opacity 0, the node gives the exact input. A row names only
the pins that it sets. The other pins keep their defaults. L is `log2(max R)`.

| Preset | Pins | What the preset corrects |
|---|---|---|
| DropShadow | Opacity: Alpha of the old node (1). Color, Extension: the values of the old node. Offset `1.41 * Offset` of the old node. Angle `0.75 - Angle` of the old node (0.85 at its default). Radius `1.3 * 2 ^ (Blur * L)`. Mip `Blur * L`. Samples 32 | The disk of Softness 1 blurs to 0.75 of the width of the old blur, so Radius is 1.4 times larger. The input goes over the shadow: the old node took the input color in proportion to its alpha and the larger of the two alphas, so a half transparent input lost its color into the shadow. The offset is in composition heights on both axes, and the blur level comes from the Mip pin, not from the size of the tile |

### Emboss

Emboss reads the height HeightRead on the encoded color of four taps at Radius composition texels left, right, above and
below the pixel, at the mip level Mip. The height comes from the map on Input 2, read in the space HeightSpace, or from
the input itself when Input 2 is not connected. The slope `(left - right, below - above)` points down the height, with y
up; its z is minus the larger of the two. The slope keeps its direction and its length goes to the power `2 ^ Sharpness`.
The light is the dot of the slope with Direction times Amount. It is a level, so it is added to the encoded color: to
the input at Colored 1, to a mid grey at Colored 0. The alpha of the input passes through. With Colored 1, Amount 0 gives
the exact input, the default. A row names only the pins that it sets. The other pins keep their defaults. L is
`log2(max R)` and lod is `1 + MapSmooth * L` of the old node.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Emboss | Amount: BumpAmount of the old node. Colored 1 when Colored of the old node is on, else 0. Direction `(x, -y, z)` of the old node. Sharpness: MapSharp of the old node. HeightRead Length. Radius `1 + 0.25 * 2 ^ lod`. Mip lod | The taps read the mip level lod: the old node put the level into the texture coordinate, so every tap read level 0. With Input 2 not connected, the input gives the height: the old wrapper did not connect Input 2. Direction has y up, as the Transform. The length is on the encoded color, as a level |

### Metallica

Metallica reads the brightest channel of the encoded color as a height. On each mip level i from 0 to Mip, four taps
`2 ^ (i - 1)` composition texels left, right, below and above the pixel give the slope `(left - right, below - above)`,
with the weight `2 ^ (-i * Shape) * saturate(Mip - i)`. The weighted slope is divided by `(0.1 * S) ^ 0.3 / 0.1`, with S
the weighted sum of the slope lengths, and multiplied by `8 * Emboss / W ^ 0.7`, with W the sum of the weights. Each axis
of the slope is bent by BumpGamma and halved. Then ColorA times `2 ^ Brightness.x` darkens toward black by
`saturate(s_A * BumpAmount.x + 0.5)`, with s_A the slope along Angle.x, and ColorB times `2 ^ Brightness.y` does the
same along the axis a quarter turn clockwise from Angle.y, faded by `saturate(1 - abs(s_A))`. The sum is the metal. The
colors are light, so the light runs on linear values. The alpha of the input passes through. Amount lerps from the input
to the metal. At the default, Amount 0, the node gives the exact input. A row names only the pins that it sets. The other
pins keep their defaults. L is `log2(max R)`.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Metallica | Amount 1. Mip `MaxRadius * L` of the old node, at most 14. Angle `-Angle` of the old node. ColorA, ColorB, BumpAmount, BumpGamma, Brightness, Emboss and Shape: the values of the old node | The taps are composition texels on both axes: the old offsets were a part of the longer side on both axes, and the old y slope was scaled by the square root of the aspect. The darkening of each color stops at black and at the full color: the old lerp went past them, to negative light. The levels come from the Mip pin, not from the size of the tile |

### RemoveGrain

RemoveGrain measures the edges on the mip levels 5, 4, 3 and 2, in that order: on each level, the change of the length of
the color to the next composition texel on x and on y. The edge value starts at 0; on each level it takes the larger of
itself and the change, times `2 ^ (Balance / k)`, with k from 1 for the level 5 to 4 for the level 2. The flatness is
`saturate(1 - (edge * SharpEdges) ^ 0.05)`, 1 in a flat area. The node reads the input at the pixel at the level
`lerp(EdgeMip, Mip, flatness ^ Falloff)`. The edge test and the read are light, so they run on linear values. The alpha
of the input passes through. With Mip 0 and EdgeMip 0, the default, the node gives the exact input. A row names only the
pins that it sets. The other pins keep their defaults. L is `log2(max R)` and W is the Width of the old node.

| Preset | Pins | What the preset corrects |
|---|---|---|
| RemoveGrain | EdgeMip 1. Mip `1 + 0.6 * saturate(W) * L`. Falloff `1 / (1 + max(W - 1, 0))`. SharpEdges and Balance: the values of the old node | Two taps per level measure the change in place of `fwidth`, which takes its difference across a block of 2 by 2 pixels, so a pixel at the edge of a tile can measure another change than its neighbour on the next machine. The levels come from the pins, not from the size of the tile. The old node read at least the level 1; EdgeMip 0 keeps the full detail at an edge |

### Frost

Frost lays the 3 by 3 taps around the pixel, Radius.x composition texels apart on x and Radius.y on y, on one path row by
row from the top left. A number n from 0 to 1 picks the point `8 * n` on the path, and the node lerps the two taps next
to that point, color and alpha. When Input 2 is not connected, n is a hash of the integer composition texel and Seed.
Else n is `frac(9 * luma)` of the encoded map, read as one picture that repeats Frequency times over the composition,
mirrored at each edge. The lerp is light, so it runs on linear values. At the default, Radius 0, the node gives the exact
input. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Frost | Radius: Pixel of the old node. Frequency: the value of the old node, with the same noise map on Input 2. Without the map: Seed 0 | Two taps in place of nine: the old spline gave a weight of 0 to seven of them. The taps are composition texels in place of tile texels. The map repeats over the composition, mirrored in the position math: the old mirror sampler repeated it over each tile. Without a map, a hash of the composition texel gives the same frost on every machine |

### KuwaharaSquare

KuwaharaSquare lays four square boxes of the side Radius composition texels toward the top left, the top right, the bottom
left and the bottom right of the pixel. The boxes share the row and the column of the pixel. Each box has Samples by
Samples taps, `Radius / (Samples - 1)` apart, at the mip level Mip. Each box gives the mean m and the variance of its taps;
the variance is the Rec.709 luma of the variance of each channel. The result is the m of the box with the lowest
variance. A smoothing is light, so the means and the variances use linear values. The alpha is reduced with the color, as
Blur. With Radius 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their
defaults. K is the KernelSize of the old node, 8 at its default.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Kuwahara | Radius K. Samples `K + 1`, at most 16 | The boxes share the row and the column of the pixel: the old boxes on the left and above the pixel left it out, so the window was half a texel off toward the top left. The taps are composition texels in place of tile texels. The alpha is reduced with the color: the old alpha was 1. The variance is the Rec.709 luma in place of Rec.601 |

### BarrelBlurChroma

BarrelBlurChroma reads Samples taps; tap i has the place `t = i / Samples` and reads at `p + d * |d| ^ 2 * (-Distort * t)`,
with d the position of the pixel from the composition center in composition heights. So a positive Distort pulls the
reads toward the center. The weight of tap i is `(lo * (1 - w), w, (1 - lo) * (1 - w)) ^ (1 / 2.2)` for red, green and
blue, with lo 1 for t up to 0.5, else 0, and w a tent that is 1 at t 0.5 and 0 at t 1/6 and 5/6. Each channel is the
weighted mean of its taps. The alpha is the mean of the tap alphas, weighted by the mean of the three weights. A blur is
light, so it runs on linear values. At the default, Distort 0, the node gives the exact input. A row names only the pins
that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| BarrelBlurChroma | Distort: the Distort of the old node. Samples: Iterations of the old node, at least 3 | Below 3 taps, the blue or the green had no weight. The barrel is round in composition heights around the composition center: the old one was in tile units, an ellipse around the center of each tile. The alpha is reduced with the color: the old alpha was 1. The sums of the weights start at 0: the old ones were not set. The old attribute `[Dafault]` has a typo, so the default of the old file did not reach the node |

### BlurNoise

BlurNoise walks Samples steps of `Length / Samples` composition heights from the pixel. Each step goes along the
direction of a noise field: the position p in composition heights is warped by `0.1 * sin(Time + 2 p)` on each axis, and
the angle is `ValueNoise(p * Size + sin(0.1 * Time)) * 2 pi - Time`. Each tap reads the input and is tinted by a lerp of
TintA and TintB on encoded values, by its direction: TintA toward the bottom left, TintB toward the top right. The weight
of a tap is `4 t (1 - t)`, with t its place from 0 to 1, and the result is the weighted mean, alpha too. The same path
from the next composition texel on x and on y gives the change of the encoded grey; the normal `(dx, 0.5, dy)` gives the
relief `Emboss * dot(normal, (0.7, 0.01, 0.7))`, a level added to the encoded color. The direction at the end of the path
shades the color by `0.65 + 0.35 * dot(direction, (0.71, 0.71))`, and the vignette multiplies it by
`lerp(1, (16 x y (1 - x) (1 - y)) ^ 0.1, Vignette)`, with x and y the composition position. Gain multiplies the light. The
smear, the shade and the vignette are light, so they run on linear values. Amount lerps from the input to the result. At
the default, Amount 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Blur_Noise | Amount 1. Samples 32. Length 0.256. Size and Time: the values of the old node. Gain 1.36. Emboss 0.5 | The relief takes two more paths in place of `ddx` and `ddy`, which take their difference across a block of 2 by 2 pixels. The mean is normalized: the old node weighted each tap twice and divided once, then multiplied by 1.7; Gain 1.36 gives the old brightness. The old 1.7 also multiplied the relief: Emboss 0.5 gives it. The noise is the shared value noise of `CMiXNoiseHash`, in composition heights, in place of a sine hash on tile UV. The vignette darkens the four edges of the composition: the old one darkened the left and the right edge of each tile. The old Iterations started at 0, which gave no picture, and the old weight was set for 32 taps. The alpha is reduced with the color: the old alpha was 1 |

### Voronoise

Voronoise reads the position `cuv * aspect * Scale + Offset`: Scale cells per composition height, square cells on any
composition. Each cell has a point and a value from the integer hash of the cell and Seed. The points are the points of
Voronoi: Jitter 0 puts each point on its cell center, and Time 1 turns each point once on a circle of radius 0.25 cell.
The value of a pixel is the mean of the values of the 5 by 5 cells around it. The weight of a cell is
`(1 - smoothstep(0, 1.414, d)) ^ k`, with d the distance to its point and `k = 1 + 63 (1 - Blur) ^ 4`: Blur 0 gives the
value of the nearest point, Blur 1 a smooth value noise. Contrast, Bias and the colors are as in Noise. A row names only
the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Voronoise | Scale: Size.y of the old node (24). Jitter: Voronoi of the old node. Blur: Blur of the old node. ColorA (0, 0, 0, 0) | The cells are square in composition heights, and the integer hash replaces the sine hash, so the cells are the same on every machine: the old Size gave Size.x cells per composition width, so the cells stretched on a wide composition. The colors lerp on encoded values. Jitter 0 puts a point on the cell center in place of the cell corner, so the cells move by half a cell. Time moves the points: the old node had no Time. The turn of Transform keeps the composition aspect: the old Transform turned with no aspect, so a turn sheared a wide picture |

### Plasma

Plasma reads the position `(cuv - 0.5) * aspect * Scale + Offset`, in composition heights from the composition center.
Three sine warps move the position, and after each warp the distances to three points give the rings of the next step.
The last rings take Frequency, and a sine of the rings gives three channels from 0 to 1. Time moves the phase of every
sine by one radian per unit. The Rec.709 luma of the three channels is the value. Contrast, Bias and the colors are as in
Noise. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Plasma | Time, Frequency (FrequencyA, FrequencyB) of the old node. ColorA (0, 0, 0, 0) | The position is in composition heights, so the plasma does not stretch on a wide composition: the old position was the UV of the texture. The colors lerp on encoded values in place of linear values. The turn of Transform keeps the composition aspect: the old Transform turned with no aspect, so a turn sheared a wide picture |

### QuasiCrystal

QuasiCrystal reads the position `(cuv - 0.5) * aspect * Scale + Offset`: Scale crests per composition height, from the
composition center. Waves plane waves, 1 to 16, run at the angles `i / Waves` of a turn; each one is `cos(2 pi (d + Time)) / 2`,
with d the position along its angle. The sum goes through a triangle wave of period 2, so the value goes from 0 to 1 and
back. Time 1 moves each wave by one crest. Contrast, Bias and the colors are as in Noise. A row names only the pins that
it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| QuasiCrystal | Scale `Scale.y * 100 / 6.283` of the old node (56 at the old default). Time: Time / 6.283 of the old node. Waves: N of the old node. ColorA and ColorB of the old node, swapped when `N (N - 1) / 2` is odd | The waves are round in composition heights: the old Scale was per composition width in x, so the crystal stretched on a wide composition. The fold takes the floor, so a negative sum folds too: the old `%` kept the sign and gave negative values. The old `+ i` of each wave is gone: it inverted the picture when the sum of 0 to N - 1 was odd, for example at N 3, so the colors swap only then. Waves is a whole number, so the loop count is fixed. The old file wrote with `[DontConvertToSRgbOnWrite]`, and the new file does not: a live check shows whether this changed the old output |

### Neurons

Neurons sends a ray from 0 along `((0.5 - cuv) * aspect, 0.5)`, so the composition center is on the axis of the view.
Each of Iterations steps, 1 to 128, moves the point by the field times the direction. The field is
`0.1 - Length * length(cos(q.xy) + sin(q.yz))`, with q the point moved by Time along z, turned by a tenth of its z and
multiplied by Scale in x and y. The value is the Rec.709 luma of `(sin(p) + (2, 5, 9)) / length(p)` at the end point p.
Contrast, Bias and the colors are as in Noise. A row names only the pins that it sets. The other pins keep their
defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Neurons | Time, Scale, Length and Iterations (Iteration) of the old node | The view is centered on the composition center and has the composition aspect: the old view took `ViewSize`, so the center was at half the height from the left edge and each tile showed its own view. The ray starts at 0: the old start point was not set. The value is clamped to 0 to 1 and the colors lerp on encoded values: the old value had no limit, so the colors extrapolated. The old defaults Scale 0, Length 0 and Iteration 0 gave no strands or a division by 0; the new defaults show the strands |

### Mandelbrot

Mandelbrot puts the point Center of the complex plane at the composition center. The composition height shows
`4 / 2 ^ Zoom` units, with the composition aspect, and the imaginary axis points up. z starts at the position and goes to
`z * z + c` for Iterations steps, 1 to 2000, and stops when it leaves the circle of radius 2. c is
`lerp(position, Control, Morph)`: Morph 0 gives the Mandelbrot set, Morph 1 the Julia set of Control. Each step adds
`1 - smoothstep(0, 2, abs(z))`, and the value is the sum divided by Iterations. Contrast, Bias and the colors are as in
Noise: ColorA outside the set, ColorB inside. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| AddonMandelbrot | Zoom `16 * Zoom + 2` of the old node (10 at the old default). Center: the point that the old Transform put at the composition center. Iterations, Control and Morph of the old node. ColorA BackgroundColor, ColorB Color | The plane has the composition aspect, so the set does not stretch on a wide composition: the old Aspect pin did nothing. The imaginary axis points up: the old one pointed down, so a Julia set shows mirrored. The escape test is `abs(z) > 2`: the old test `z > 2` stopped only on a positive real or imaginary part. The colors lerp on encoded values, and the alpha is the lerp of the two alphas in place of 1. The old Transform was all zeros by default, so the old default showed one flat color. The scale and the turn of the old Transform have no pin: Zoom and Center take its place |

### Electricity

Electricity reads the position `cuv - 0.5`, in parts of the composition width and height, so the flash crosses the
composition on any aspect. The height of the flash at x is `Height * (2 n - 1) * (1 - x * x)`, with n the value noise of
`CMiXNoiseHash` at `Scale * (x, Time - VertexNoise * abs(y), Time)` and Seed. A second flash at `x + y` adds width. The
glow is `1 - (0.5 (3 d0 + d1)) ^ (GlowFalloff / 10)`, clamped to 0 to 1, with d0 and d1 the distances to the two flashes.
The ambient glow is `AmbientGlow * (1 - x^2) * (1 - (AmbientGlowHeightScale * y)^2)`. The light is
`(20 * GlowStrength * glow^2 + ambient^2)^2`. The light is a coverage: up to 1 it mixes ColorA and ColorB in linear
light, the alpha too, and above 1 it adds ColorB times the rest, a core brighter than 1 in a float texture. A row names
only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| AddonElectricity | Scale 128, the size of the noise volume of the old wrapper. Time, Height, VertexNoise, GlowStrength, GlowFalloff (GlowFallOff), AmbientGlow and AmbientGlowHeightScale of the old node. ColorA BackgroundColor, ColorB ElectricityColor | The value noise of `CMiXNoiseHash` replaces the noise volume, so no texture is loaded and Seed gives another flash. The light above 1 adds ColorB to the full ColorB: the old lerp extrapolated, so a background that is not black went negative around the flash. The glow is clamped to 0 and above: far from the flash the old glow went below 0, and its square came back as a faint light |

### Grain

Grain gives each grain of Size composition texels three values from the integer hash of the grain, the whole unit of
Time and Seed, one per channel. GreyScale 1 takes the first value for the three channels, a grey grain; 0 keeps one value
per channel, a colored grain; a value between is a lerp. The values go from -0.5 to 0.5. The grain is a level: Amount
times the values adds to the encoded color, and the result decodes, never below 0. The alpha stays. At the default,
Amount 0, the node gives the exact input. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Grain | Amount: set by eye, 0.1 to start. Seed: Seed of the old node. GreyScale: 1 when GreyScale of the old node, else 0 | The old node gave no grain on the input: it returned a random pattern of four channels, the alpha too, and read the input only to warp that pattern, at another place of the texture, so it was not tile safe and its Amount and GreyScale did nothing. The integer hash of the composition texel replaces the sine hash of the UV, so the grain is the same on every machine. Time gives a new grain at each whole unit |

### SolidColor

SolidColor gives every pixel of the composition the linear value of Color, its alpha too. The name is not `CMiXColor`:
`CMiXColor_DrawFX` already gives a node with that name. A row names only the pins that it sets.

| Preset | Pins | What the preset corrects |
|---|---|---|
| AddonColor | Color of the old node | Nothing: the old node was already correct. The file is on the base, so it renders any tile of the composition |

### TexCoord

TexCoord writes the composition position of each pixel after Transform: x in red, y in green, from 0 at the top left to 1
at the bottom right. Blue is 0 and alpha is 1. The output is data, not a color: a filter that reads it must take the
values as they are, with no sRGB step. The output format is `R32G32B32A32_Float`: a 16 bit float has too few bits for the
position of a texel at 4K. The file has no pin of its own.

| Preset | Pins | What the preset corrects |
|---|---|---|
| TexCoord | None | The position is the composition position in place of the UV of the tile, so two tiles continue each other. The 32 bit float replaces the 16 bit float of the old node, so the position of each texel is exact at 4K |

### Lava

Lava reads the position `(cuv * aspect * Scale + Offset, Time)`, as Fbm. Each cell corner takes a gradient from the
integer hash of the corner and Seed, mapped as the permutation of the old classic noise maps its value: a point near an
octahedron. Each gradient is scaled by `1.79 - 4.27 * Phi * g . g`, so Phi 0 keeps the lengths and a higher Phi weakens
the long gradients. The noise is `2.2` times the quintic lerp of the corner dots. Octaves octaves, 1 to 8, each at twice
the frequency and half the amplitude, add their absolute values. The sum is not divided, so it can pass 1. Contrast, Bias
and the colors are as in Noise. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Lava | Time `0.4 * Time` of the old node. Phi of the old node | The cells are square in composition heights: the old node had 4 cells per composition width and per composition height. The integer hash replaces the permutation polynomial, so Seed gives another noise. The value is clamped to 0 to 1 and the colors lerp on encoded values: the old lerp ran on linear colors with a value up to about 2, so the colors extrapolated past ColorB. Each octave moves its cell corners away from the corners of the octave before |

### Pillow

Pillow takes on each axis `e = 1 - 2 * abs(cuv - 0.5)`: 1 on the center line, 0 at the edges of the composition, in parts
of the composition, so the shape fills the frame on any aspect. Each axis gives `smoothstep(0, 1 - Size, e) ^ Falloff`,
and the coverage is the product of the two axes. Size is the width and the height of the full middle, as parts of the
composition. The coverage is light, so it mixes ColorA (at the edges) and ColorB (in the middle) in linear light, the
alpha too. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Pillow | Size: Amount of the old node. Falloff `2 ^ Gamma` of the old node. ColorA BackgroundColor, ColorB VignetteColor | The Transform of the base is the identity by default: the old tTex was all zeros by default, so the old default showed only VignetteColor. Size is clamped to 0 to 1, so the smoothstep never turns around. The Transform turns around the composition center with the composition aspect |

### ColorDistance

ColorDistance measures the distance d of A and B at each pixel in Oklab, with the difference of the alpha: black to
white is 1. The edge of Wipe travels over d from 0 to 1 as Fader goes from 0 to 1, so the pixels where A and B are alike
change to B first. Softness is the width of the edge in Oklab distance, and Invert turns the travel end to end. Then B
covers every pixel by `Fader ^ FadePower`. Fader 0 gives the exact A, Fader 1 the exact B. A row names only the pins
that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ColorDistance | FadePower: InterpolationPower of the old node. Softness 0 | The distance is perceptual: the old node took the length of the linear RGBA difference, so the dark pixels changed first. The inputs are read with a clamp in place of a repeat, and B is the same tile as A |

### WaveWipe

WaveWipe moves the read along Angle, in cycles counterclockwise with y up, by `Amplitude * w * sin(2 pi * Frequency * w * x)`,
with x the place of the pixel across Angle in composition heights from the composition center. A takes the weight
`w = Fader`, B the weight `w = Fader - 1`, so the wave grows and gets denser toward the middle of the change, and each
input is in place at its own end. A and B mix by Fader, the alpha too. Fader 0 gives the exact A, Fader 1 the exact B.
The read clamps at the edge of the input. A row names only the pins that it sets. The other pins keep their defaults.
a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Wave | Angle -0.25, Amplitude: Deform of the old node, Frequency `Frequency / (2 pi * a)`. Horizontal: Angle 0, Amplitude `-a * Deform`, Frequency `Frequency / (2 pi)` | Close, not the same: the wave starts at the composition center, not at the left or the top edge of the tile, so it continues over the tiles. B takes the wave on its way in: the old B stayed in place. The read clamps at the edge in place of the sampler of the old node |

### CircleStretch

CircleStretch grows a circle from Center, in composition heights with y up, as Wipe Circle: at Fader 1 it covers the
farthest corner. Softness is the width of the edge and Invert turns the travel end to end, so the circle closes on
Center. Each pixel reads along the ray from Center through it, and E is the distance from Center to the edge of the
composition on that ray. Inside the circle of radius r, a pixel at the distance d reads B at `d * E / min(r, E)`: the
whole ray of B squeezed into the disk. Outside, it reads A at `(d - r) * E / (E - r)`: the whole ray of A squeezed into
the ring. Fader 0 gives the exact A, Fader 1 the exact B. A row names only the pins that it sets. The other pins keep
their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Circle_Stretch | Input A: Input 2 of the old node. Input B: Input of the old node. Softness 0 | The old node showed its second input at Fader 0, so the inputs swap. The circle grows to the farthest corner, so Fader 1 gives the exact B: the old radius was `Fader * Radius`, and Radius 0, its default, never showed the first input. The circle is round on any composition, and the disk reads B along the ray from Center. The ring reads the whole ray of A up to the edge of the composition: the old ring stopped short of the edge |

### Slide

Slide moves the two inputs along Angle, in cycles counterclockwise with y up, as two pictures side by side. W is the
width of the composition along Angle. A moves by `Fader * W` and B follows it at W behind, so B is in place at Fader 1.
The seam is the edge of Wipe Linear: Softness is its width in composition heights, and Invert turns the travel end to
end, so the pictures move against Angle. Fader 0 gives the exact A, Fader 1 the exact B. A row names only the pins that
it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Slide | Angle 0.5, or 0.25 when Horizontal | The slide moves the whole composition: the old node moved each tile on its own and wrapped B with `frac`. Angle gives every direction. Softness gives a soft seam |

### Morph

Morph takes the luma of A and of B on the encoded color at each pixel, and `v = luma A + luma B - 1`, from -1 to 1. The
read moves by `v * Strength` composition heights along Angle, in cycles counterclockwise with y up. A takes the move
with the weight Fader, B with the weight Fader - 1, so the two pictures flow into each other and each input is in place
at its own end. A and B mix by Fader, the alpha too. Fader 0 gives the exact A, Fader 1 the exact B. The read clamps at
the edge of the input. A row names only the pins that it sets. The other pins keep their defaults. a is R.x / R.y.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Morph | Angle -0.25, Strength: Strength of the old node. Horizontal: Angle 0, Strength `a * Strength` | The value is the luma: the old node put a `float2` into a `float`, so it took red plus blue minus 1. The read clamps at the edge in place of a repeat, and the move is in composition heights, so it continues over the tiles. The neutral luma is encoded 0.5: the old neutral was linear 0.5, encoded 0.735 |

### Blood

Blood is Slide with a progress per column. A value noise n of the place across the move, with NoiseScale cells per
composition height and Seed, gives each column the progress `min(Fader * (1 + Drip * n), 1)`: a column with a high n
leads, so the change drips. Each column then moves as Slide: A by its progress times W, B one width W behind, with the
seam of Wipe Linear, Softness and Invert. Angle is in cycles counterclockwise with y up: -0.25 drips down. Fader 0 gives
the exact A, Fader 1 the exact B. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Blood | Seed: from RandomSeed of the old node | The lead of a column comes from the noise of the composition position: the old node read the red of A along the row RandomSeed.y, a read across the composition, so the drip changed with the picture. The slide moves the whole composition: the old node moved each tile on its own and wrapped B with `frac` |

### DispersionBlur

DispersionBlur blurs A with a disk of the radius `Fader * Radius` and B with a disk of the radius `(1 - Fader) * Radius`,
in composition heights, so A blurs out while B comes in sharp. Each disk is the mean of Samples taps, 1 to 64, on the
golden angle spiral, the alpha too. A blur is light, so it runs on the linear color. A and B mix by Fader. Fader 0 gives
the exact A, Fader 1 the exact B. The read clamps at the edge of the input. A row names only the pins that it sets. The
other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Dispersion_Blur | Radius: Radius of the old node. Samples 64 | The disk is round on any composition: the old radius was in tile texture units, so the disk was an ellipse on a wide image. The alpha is the mean of the taps: the old sum started at an alpha of 1. The taps sit in the middle of their rings, so the first tap is not on the pixel |

### AngularFlow

AngularFlow cuts the composition into square cells of Size composition texels, with a cell center at the composition
center. The map on Input 3 is read once per cell, at its center, in linear and then encoded, as the map of Displace.
Red above Neutral steps right and below steps left; green above Neutral steps down and below steps up. The step is
Amount composition heights on each axis, and Direction, in composition heights with y up, adds the same move to every
cell. A stays in place. B reads at the move times `1 - Fader`, so it flows into place. A and B mix by Fader. Fader 0
gives the exact A, Fader 1 the exact B. With no map, only Direction moves B. A row names only the pins that it sets. The
other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| AngularFlow | Input 3: Input 3 of the old node. Size `R.y / SquareSize`. Amount `0.01 * Scale`. Direction `0.01 * (a * Direction.x, -Direction.y)` of the old node, a is R.x / R.y. Fader: Progress of the old node | The cells are square and continue over the tiles: the old cells were in tile texture units. The map is read at the center of a cell, not at a cell corner. B moves into place at Fader 1, so Fader 1 gives the exact B: the old B kept its step at Progress 1. Green steps down above the neutral value, as the map of Displace: the old green stepped up. The step is the same on x and y: the old x step was a times the new one. The map is encoded before the compare: the old node compared the linear map with 0.5 |

### VerticalFlow

VerticalFlow reads a value of A by Read, on the encoded color, and moves the read of B by `value * Amount` composition
heights along Angle, in cycles counterclockwise with y up: -0.25 reads below. A stays in place. B reads at the move times
`1 - Fader`, so the bright parts of A pull B the most and B flows into place. A and B mix by Fader. Fader 0 gives the
exact A, Fader 1 the exact B. The read clamps at the edge of the input. A row names only the pins that it sets. The
other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| VerticalFlow | Read Red. Amount: Scale of the old node. Fader: Progress of the old node | B moves into place at Fader 1, so Fader 1 gives the exact B: the old B kept its move at Progress 1. The red is read on the encoded color, so mid grey moves B by half of Amount on any texture. The read clamps at the edge in place of a repeat. Angle gives every direction |

### DisplaceEcho

DisplaceEcho is a feedback. Input B is the last frame: the engine feeds the output of the node back into it. The map on
Input 3 holds in red and green the composition position, 0 to 1 with y down, that each pixel reads from, as the output of
TexCoord: TexCoord itself moves nothing. The map values are data, read as they are, at the center of the texel. A stays
in place. B reads at `lerp(pixel, map position, Speed * (1 - Fader))`, so each frame moves the trails by the map, and
Fader is the part of the last frame that stays. With no map, B stays in place. Fader 0 gives the exact A, Fader 1 the
exact B. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Displace_Echo | Input B: the output one frame before, Input 3 of the old node. Input 3: the map, Input 2 of the old node, as a composition position. Fader: Fade of the old node. Speed `Speed / (1 - Fade)` | The map is read at the texel center: the old node read it half a texel off, at the corner of four texels, so the trails slid 0.25 pixel to the bottom right each frame and blurred (audit B2). A stays in place: the old node moved A too. The map holds composition positions, so the trails continue over the tiles. Fader 1 gives the exact B |

### WaveScrawler

WaveScrawler takes the angle t of the pixel seen from Center, in composition heights with y up: 0 on +x, a half turn on
-x, the same above and below. The butterfly curve of Temple Fay, `exp(cos u) - 2 cos(4u) + sin((2u - pi) / 24) ^ 5` at
`u = t * Waves`, from -2.7 to 5.7, times Amplitude gives the move of the read in composition heights along Angle, in
cycles counterclockwise. A takes the move with the weight Fader: red at `1 - Chromatic` and blue at `1 + Chromatic`
times the move, green and the alpha at the move. B takes the move with the weight `1 - Fader`, so each input is in place
at its own end. A and B mix by Fader. Fader 0 gives the exact A, Fader 1 the exact B. The read clamps at the edge of the
input. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| Wave_Scrawler | Amplitude 0.1. Waves: Waves of the old node. Chromatic: ColorSeparation of the old node | Close, not the same: the curve takes the angle from Center. The old node took the arc cosine of x of a vector that it did not normalize, with a pole that moved with Fader and Amplitude, so the old Amplitude has no pin. The move is in composition heights along Angle: the old move was the same number on both axes of the tile texture. The fifth power gives no NaN on a negative base. The alpha of A is kept: the old node set it to 1 |

### ThresholdDiscard

ThresholdDiscard measures the distance d of A to Key Color in Oklab, with the difference of the alpha, as Keying. The
edge of Wipe travels over d from 0 to Range as Fader goes from 0 to 1, so `Fader * Range` is the threshold: B shows
where A is nearer to the key. A pixel farther than Range changes at Fader 1. Softness is the width of the edge in Oklab
distance, and Invert turns the travel end to end, so B shows where A is far from the key. Fader 0 gives the exact A,
Fader 1 the exact B. A row names only the pins that it sets. The other pins keep their defaults.

| Preset | Pins | What the preset corrects |
|---|---|---|
| ThresholdDiscard | Key Color: the sRGB encode of Discard of the old node, a raw value compared with the linear color. Invert 1. Fader `1 - Threshold`. Softness 0 | The old node kept A near Discard and showed B elsewhere, so the preset inverts. The distance is perceptual: the old node took the length of the linear RGBA difference. Softness gives a soft edge in place of the hard compare, and Fader 1 gives the exact B |

## Removed shaders

These files were in the repository before this work. The project uses the package originals.

| File in the package | Reason | Pad reach |
|---|---|---|
| `VL.Addons.Stride/shaders/Common/AddonColorUtility.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/Common/AddonShaderUtils.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/Common/InvertOperations.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/Common/NoiseFunctions.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/Common/Spectral.sdsl` | Pure include | n/a |
| `VL.Stride/Effects/HappyLibs/HappyCalc.sdsl` | Pure include | n/a |
| `VL.Stride/Effects/HappyLibs/HappyNoise.sdsl` | Pure include | n/a |
| `VL.Stride/Effects/HappyLibs/HappyTransform.sdsl` | Pure include | n/a |
| `VL.Stride/Effects/HappyLibs/VectorUtils.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/TextureFX/Filters/TriColorOperations.sdsl` | Pure include | n/a |
| `VL.Addons.Stride/shaders/TextureFX/Filters/HSCB_Internal_TextureFX.sdsl` | Per pixel | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Invert_Internal_TextureFX.sdsl` | Per pixel | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Pulse_Internal_TextureFX.sdsl` | Per pixel. Never copied. The Pulse filter of CMiX uses the package node. | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Threshold_Internal_TextureFX.sdsl` | Per pixel. `fwidth` needs 2^L aligned tiles. | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Filters/TriColor_Internal_TextureFX.sdsl` | Per pixel | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Utils/SetAlpha_Internal_TextureFX.sdsl` | Per pixel. A graph on the `AlphaMask` pin must be tile safe. | 0 |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Kuwahara_Internal_TextureFX.sdsl` | Texel unit neighbourhood | `1.42 * KernelSize` |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Kuwahara_Papari_Internal_TextureFX.sdsl` | Texel unit neighbourhood | `Radius` |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Kuwahara_PolynomalWeighting_Internal_TextureFX.sdsl` | Texel unit neighbourhood | `Radius` |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Kuwahara_Anisotropic_Internal_TextureFX.sdsl` | Texel unit neighbourhood. `Texture1` must be the same tile. | `1.04 * Radius` |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Kaleidoscope_Internal_TextureFX.sdsl` | Unbounded gather. Its own file is `CMiXKaleidoscope`: single machine beyond the pad. | n/a |
| `VL.Addons.Stride/shaders/TextureFX/Filters/Transform_Internal_TextureFX.sdsl` | Unbounded gather. Its own file is `CMiXTransform`: single machine beyond the pad. | n/a |

The folder `HappyLibs/` is gone. `Utils/` holds `SetAlpha_CMiX`. `Common/` holds the two old tile mixins and the CMiX bases and mixins of the Layers section.

## Verification

Verification runs in vvvv. Follow section 4 of `docs/tiled-rendering.md`.

1. **Compilation.** vvvv gamma compiles every shader. Check the node browser and the shader error window. The project must reference VL.Addons.Stride 0.5.5 or newer.
2. **Identity test.** Set `TileOffset = (0, 0)`, `TileSize = (1, 1)` and `CompositionResolution` to the output size. The output must be identical to the original shader. There are two exceptions:
   * HeightShadows: the jitter seed is now the texel index, so the noise pattern is different.
   * Displace and Halftone: the sampler changed from Wrap to Clamp, so a band along the composition border is different.
3. **Compliance test.** Render two instances with overlapping tiles. Align the tiles to multiples of 2^L. Crop the overlap from each and subtract. The difference must be zero for every changed shader when the pad is larger than the reach.
4. **Pad test.** For each G3 and G5 shader, set the pad to 0. A seam must appear at the tile edge. Set the production pad. The seam must disappear.
5. **Mip alignment test.** For `BlurPass1_CMiX`, `BlurPass2_CMiX`, `BlurPass3_CMiX`, `Edge_CMiX`, `HeightShadows_Pass1_CMiX`, and `CMiXBlur`, `CMiXEdge` and `CMiXConvolution` with a Mip above 0, `CMiXSharpen` with an Amount above 0, `CMiXNormalMap` with a Mip or a Shape above 0, `CMiXKuwahara` with a Mip above 0, `CMiXBlurGlow` with an Amount above 0, `CMiXDropShadow` with a Mip above 0, `CMiXEmboss` with a Mip above 0, `CMiXMetallica` with an Amount above 0, `CMiXRemoveGrain` with a Mip or an EdgeMip above 0, and `CMiXKuwaharaSquare` with a Mip above 0, repeat test 3 with tile origins that are not multiples of 2^L. A mismatch must appear. Align the tiles. The mismatch must disappear.

`LinearSampler` and `Sampler0` declare no address mode. The shaders use the Stride default, which is expected to be Clamp. Verify this default once.

## Uber test patch

This patch compares one uber shader with its old VL.Addons node in vvvv 8.0-0123. The uber files carry the prefix `CMiX` and live in this folder, next to the old copies. Their enums are in the C# project `CMiX.Engine\csharp\CMiX.Shaders`.

1. Build the enums: run `dotnet build src` in `CMiX.Engine\csharp\CMiX.Shaders`.
2. Create the test document in `CMiX.Engine`, next to `CMiX_ENGINE.vl`, so that vvvv finds this `shaders` folder.
3. Reference `CMiX.Engine\csharp\CMiX.Shaders\src\CMiX.Shaders.csproj` as a project dependency of the document, as the engine does with `CMiX_ENGINEUtils`.
4. Reference VL.Stride and VL.Addons.Stride.
5. Connect a 4K picture to the old node and to the uber node.
6. On the uber node, set `Composition Resolution` to the size of the texture, `Tile Offset` to (0, 0) and `Tile Size` to (1, 1). This is the identity.
7. Set the pins of the uber node to the values of a preset. Set the old node to the same look.
8. Show the two outputs side by side. Connect them to a Difference, then to a Max over the frame. The Max is the largest difference.
9. Measure the frame time of both nodes with a GPU timer of VL.Stride. Search the help browser for Profiler, GPU, Timer and Query. Step 3.6 of the plan records the node that works.
10. Do the four tile tests of the section Verification:
    * The identity: test 2.
    * Two overlapping tiles, subtracted: test 3.
    * The pad at zero: test 4.
    * The mip alignment: test 5.

### Open points that Threshold settles

Write the result after each item.

* The pin `Read` shows the names. A change of the enum needs a restart of vvvv, or not:
* The output with no strip on `Input 2`:
* `Mix` fed by a SampleTexture node:
* The four sample modes on a rotated input:
* The GPU timer node that works, and its noise:
* The cost of the strip read:
* The cost of the `ValueRead` switch:
* The cost of an unused `InTex0`:
* The timing against the old Threshold:

