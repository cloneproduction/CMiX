# Shader audit: visual defects of the filters and sources

Audit of 2026-12-02, from the code only. Nothing is changed. The owner sees small differences: a filter at its
default values changes the image a little, ASCII and Echo looked wrong. The files are `CMiX.Engine/shaders/**`, the
three VL.Addons shaders the engine uses as they are (HSCB, ASCII, Echo), and the filter classes of
`CMiX_ENGINE.Definitions.vl`. The new CMiX bases and `CMiXThreshold` are not in this audit.

The old shaders and the VL.Addons shaders are not changed (decision of the owner, 2026-12-02). The findings are the
acceptance list of the new CMiX shaders that replace them: section 4.

## 1. The pipeline, as the code says

| Fact | Where | What follows |
|---|---|---|
| A filter node of VL.Stride renders into a texture of the input view format and the input size. Output Format and Render Format default to None, Output Size to zero, and the engine sets none of them on a filter | `EffectShaderNodes.TextureFX.cs` of VL.StandardLibs; the HSCB class of the engine has every one of these pins unconnected | The format of a chain is the format of its source: 16 bit float after Gradient, CheckerBoard, GradientMesh, Feedback, Pulse, GeometryFX; 8 bit sRGB after Liquish; the file format after a Texture |
| An 8 bit input is read in linear: the factory gives the shader an sRGB view unless the shader says `[DontConvertToLinearOnRead]`. The output is written into a view of the input format | the same file, `GetTexturePinsToManageInternal` and the `usedRenderFormat` branch | For a 16 bit float chain there is no conversion. For an 8 bit chain the conversion runs on read and on write once per filter; a plain UNorm (not sRGB) input is the case to test, see section 3 |
| Apply false passes the input through | the same file | A disabled filter is exact |
| `FilterBase.Shading()` is `lerp(InTex0(), Filter(col), Control)`; `InTex0()` is `Texture0.SampleLevel(Sampler0, TexCoord, 0)` | `FilterBase.sdsl`, `TextureFX.sdsl` | A filter that returns its input is exact when the output size is the input size, which it is |
| The Blend card of a filter (IsEnabled, BlendMode, Opacity) is read by two classes only: Pulse and GeometryFX. HSCB and every other filter class have no Blend node | `Name="Blend"` of `CMiX.Engine.Texturing.Filters` in the engine: 2 uses | The Blend card of most filters does nothing today. The new `CMiXFilterBase` has the Mix and the Blend Mode in the shader, so this closes with the switch |
| The two Blend mixers in the engine are the VL.Addons `Blend` node, whose `BlendOperations.sdsl` has the compositing error that `CMiXBlendOperations.sdsl` fixed (the missing `as / ar` factor on the blend term) and swaps backdrop and source in `ComputeAlpha` | `VL.Addons.Stride/shaders/TextureFX/Mixer/BlendOperations.sdsl` line 5 and 60; `CMiXBlendOperations.sdsl` line 7 | Pulse and GeometryFX blend a half transparent top layer too bright. The fixed copy is used by the layer composite only (`UVLayerComposite_ShaderFX`, `SetAlpha_ShaderFX`) |
| HSCB at its defaults (Hue 0, Saturation 1, Contrast 0, Brightness 0) returns the input to float precision: the HSV round trip has an epsilon of 6e-8, the normalize guards black, alpha is kept | `HSCB_Internal_TextureFX.sdsl`, `AddonShaderUtils.sdsl` | The difference the owner sees after an HSCB is not in the HSCB math. It is in the pipeline: section 3 says how to find it |

## 2. Findings, ranked by what the user sees

The line numbers are of the files on 2026-12-02. "Default" means the values of the Core model.

### A. Wrong at the default values

| # | File | Line | What the code does | What the user sees | Fix |
|---|---|---|---|---|---|
| A1 | `Filters/Tiles_CMiX_TextureFX.sdsl` (Pixelate) | 17-19 | At X = Y = 0.5 the cell is half a texel. `round` of a `.5` tie puts the sample a quarter texel off the centre, and the linear sampler mixes 25 % of the neighbour | The default Pixelate moves the image a quarter pixel up and left and makes it soft | `sz = R / clamp(FactorXY.Compute(), 1, R); snapped = (floor((cuv - 0.5) * sz) + 0.5) / sz + 0.5;` and sample with `PointSampler` |
| A2 | `Filters/Edge_CMiX_TextureFX.sdsl` | 95, 110, 117 | `v = Lod(CompositionResolution) * Radius` is mip level 11 at Radius 1: every tap reads the 1 by 1 mip. Contrast default 1 is not neutral. The lerp is not clamped and the alpha becomes 1 | No edges at the default, a flat background colour, transparent pixels turn opaque | `float v = max(log2(rad), 0);` and `float4 r = lerp(bg, edge, saturate(col)); r.a *= tex0col.a;` |
| A3 | `Filters/LEDPanel_CMiX_TextureFX.sdsl` | 40-42, 54 | `uvPixel` is the corner of the cell, not its centre, read with the linear sampler. `col += 0.005` lifts every channel, alpha too | The image moves half a cell and bleeds across cells. Black turns dark grey, transparent areas get a veil | `uvPixel = normalizedPixelSize * (floor(offsetUV / normalizedPixelSize) + 0.5)`, `PointSampler`, remove `col += 0.005` |
| A4 | `Filters/Dither_CMiX_TextureFX.sdsl` | 22-46, 89-97 | The limit is `(1..64) / (Threshold * 10)`, up to 6.4, compared in linear | White gives 19 % dots: the image is almost black at the default | `limit = (dither + 0.5) / 64 * Threshold;` compare the sRGB encoded value |
| A5 | `Filters/Invert_CMiX_TextureFX.sdsl` | 20, 63-65, 76-78 | Mode 0 linearizes a value that is linear already. Value and Luma invert in linear | sRGB 50 % grey inverts to 90 %, not 50 %. Values above 1 go negative | `c.rgb = SRGBToLinear(1 - LinearToSRGB(saturate(c.rgb)));` the same for V and L |
| A6 | `Filters/Displace_CMiX_TextureFX.sdsl` | 16-23 | The neutral value is 0.5, an 8 bit map holds 128/255; a float map is linear | A neutral map moves the image 0.4 px and softens it. A mid grey float layer moves it 3 % | Offset default `128/255` for 8 bit; `offset.rg = LinearToSRGB(offset.rg)` for a float map |
| A7 | `ShaderFX/SetAlpha_ShaderFX.sdsl`, `ShaderFX/AlphaMask_ShaderFX.sdsl` | 35; 58 | `col * (a * opacity)` multiplies the colour too: premultiplied out, while `NormalBlend` and `UVLayerComposite` take straight alpha | A layer at opacity 0.5 shows at 25 %. Soft mask edges get a dark fringe | `return float4(col.rgb, col.a * a * opacity);` and `col.a *= alpha;` Check in the patch that this output goes into NormalBlend |
| A8 | `ShaderFX/SetAlpha_ShaderFX.sdsl`, `Utils/SetAlpha_CMiX_TextureFX.sdsl`, `AlphaMask_ShaderFX.sdsl` | 23; 27; 46-54 | The mask is read in linear. Luma is `(max + min) / 2` | A mask painted at 50 % grey gives 21 %. Blue and yellow give the same luma | `[DontConvertToLinearOnRead]` on the mask; luma `dot(rgb, float3(0.2126, 0.7152, 0.0722))` |
| A9 | `Utils/SetAlpha_CMiX_TextureFX.sdsl`, `SetAlpha_ShaderFX.sdsl` | 6, 37; 12, 33 | `Invert = true` in the shader with a white mask gives alpha 0; the case order of the switch is not the `AlphaChannel` enum (case 5 is Red, cases 8 to 12 are missing, `alpha` has no start value) | The output is transparent unless the patch sets Invert; a channel choice can pick another channel | Default `false`; one switch in the order of the enum |

### B. Wrong when the user moves a value

| # | File | Line | What the code does | What the user sees | Fix |
|---|---|---|---|---|---|
| B1 | `Filters/ASCII_CMiX_TextureFX.sdsl` (and the VL.Addons copy) | 30-31, 35, 37-39, 43 | `pow(grey, 5)` on linear; `round(grey * 176)` reaches 176, one glyph past the atlas; the glyph and the cell lookups land on texel edges; `normalize * sqrt(3)` gives 1.73 for a pure colour | Midtones get no glyph; white areas show stripes; doubled or missing rows in the glyphs that differ per peer; saturated colours blow out in Add and Screen. This is the ASCII the owner saw | `grey = pow(saturate(LinearToSRGB(mx)), 5); idx = min(floor(grey * N), N - 1);` lookups at the texel centre (`+ 0.25` and `+ 0.5 / CompositionResolution`); `c.rgb / max(mx, 1e-5) * letter`. The glyph is 8 by 12, so the cell must keep 2:3 |
| B2 | VL.Addons `Displace_Echo_Internal_TextureFX.sdsl` (Echo) | 17 | Samples the map at `TexCoord + 0.5 / ViewSize`, the corner between 4 texels | Every frame drifts 0.25 px to the bottom right and blurs: the trails slide and smear. This is the Echo the owner saw | Sample at `streams.TexCoord` |
| B3 | `Filters/Halftone_CMiX_TextureFX.sdsl` | 31, 45, 59, 63, 88-90, 122-129 | Cells and radii in composition UV with no aspect. `rad / s` with s 0 for black is NaN. No clamp | Oval dots on 16:9; black cells become NaN blocks that spread in blur and mips | Aspect factor on the cell math; `max(s, 1e-5)`; `saturate` the result; `SampleLevel(..., 0)` |
| B4 | `CMiXBlendOperations.sdsl` | 183, 203, 213, 218, 243, 248, 318, 324, 133 | The 0.5 pivot of Overlay, Hardlight, Pinlight, Softlight, VividLight, LinearLight, GrainExtract, GrainMerge, HardMix is in linear | A top layer at sRGB 50 % grey is not neutral; GrainMerge shifts the image | Encode before, decode after, as `CMiXBlendModes.sdsl` does already for the new filters |
| B5 | `CMiXBlendOperations.sdsl` | 28, 193, 198, 273, 329 | Divide, ColorDodge, GeometricMean, AdditiveSubstractive give inf or NaN; `ComputeAlpha` keeps the NaN | Black or garbage where the top layer is transparent black, or white over black | `if (source.a <= 0) return backdrop;` and `c0 / max(c1, 1e-5)` |
| B6 | `Filters/Edge_CMiX_TextureFX.sdsl` | 96-97 | `ts = 1 / min(res)` on both axes | Vertical edges 1.78 times thicker than horizontal ones on 16:9 | Taps in texels: `uv + off / CompositionResolution / TileSize` |
| B7 | `Filters/BlurPassBase_CMiX.sdsl`, `HeightShadows_Pass0`, `Pass1` | 13-18; 92; 66-83 | The mip chain and the border sampler belong to the tile, the LOD to the composition | Seams between peers at high blur; shadows cut at the tile edge | A tile overlap is the real fix. As a minimum, clamp at the tile edge and border only at the composition edge |
| B8 | `Filters/Texturize_CMiX_TextureFX.sdsl` | 15, 44, 54 | No TileParams; `dx` centred on UV 0 | Each peer repeats the grid; the patches smear the corner colour | `dx + 0.5`, add TileParams. Not used by the engine today |
| B9 | `ShaderFX/TextureControlTriangleSingle_ShaderFX.sdsl` | 21-23 | `mul(float2, float4x4)` drops the translation and turns around UV 0 | The translation of the transform does nothing; scale and rotation turn around the corner | The mapping of `TransformTexture_ShaderFX` line 18 |
| B10 | `Sources/Gradient_CMiX_TextureFX.sdsl`, `Sources/Noise` | 30; 45 | `pow(fade, 2.2)` with a negative fade; a lerp with a negative noise | A black NaN band outside the ramp; negative colours | `pow(saturate(fade), Gamma)`; `saturate(noise)` |
| B11 | `Filters/Invert_CMiX_TextureFX.sdsl` | 54-55 | Invert Alpha ignores Factor | At Factor 0 the alpha is still inverted | `c = lerp(o, c, Factor)` |
| B12 | `Filters/TexArrayBlend_CMiX_TextureFX.sdsl` | 18 | The loop starts at `i = ArraySize`; alpha adds up to 2 | Out of range read | Not used by the engine. Remove with the switch |

### C. Clean

TileParams, ScreenTile, BlurPass1 to 3 (except B7), ShiftRGB, Noise, MyNoise, Liquish, BubbleNoise, Voronoi_Border,
Voronoi_Dots, Gradient_Mesh, Checkerboard (cells not square on 16:9, by design or not), CMiXFeedback_ComputeFX,
CMiXColor_DrawFX, Instancing_DrawFX, NormalBlend_ShaderFX, TransformTexture_ShaderFX, MyShaderPart, HSCB at default.

## 3. The HSCB case: what to test in vvvv

The HSCB math is exact at default. The difference comes from the chain, not from the filter. Two tests, five minutes:

1. Put an `Info (Texture)` on the input and on the output of the HSCB node, and compare the sizes and the formats. A
   block compressed input (BC1 to BC7, a DDS) comes out as `R8G8B8A8_UNorm_SRgb`: the decompression is the change. A
   different size means the input is not the composition size and the layer composite resamples it twice.
2. If both are 16 bit float of the same size, subtract input and output with a Difference blend and multiply by 100. A
   plain noise pattern means the 16 bit rounding of the HSV round trip; it is invisible without the multiply and needs
   no fix.

## 5. Color space: the rule and the check of the new shaders

What VL.Stride does, from `EffectShaderNodes.TextureFX.cs` and `TextureInputPinsManager.cs` of VL.StandardLibs:

| The texture that enters a filter | What the shader reads | What the shader writes |
|---|---|---|
| 16 bit float (the CMiX sources Gradient, CheckerBoard, GradientMesh, Feedback, Pulse, GeometryFX) | the linear values as they are | linear values |
| 8 bit `_SRgb` (Liquish, an image loaded as sRGB) | linear values, the hardware decodes | the hardware encodes into the sRGB view |
| 8 bit `_SRgb` with `[DontConvertToLinearOnRead("Name")]` on that texture | the encoded values as they are: for a data texture (a displacement map) | the same as above for the output |
| 8 bit plain `_UNorm` (a video, an image loaded without the sRGB flag) | the encoded values as they are: nothing decodes | the same values back, nothing encodes |

So a filter on a plain UNorm texture runs its math on encoded values while the same filter on a float or sRGB texture
runs it on linear values. A shader cannot see the difference. The engine must give every chain a float or an sRGB
texture: an `Info (Texture)` on the output of every Texture source and every video player tells which ones do not.

The rule of the plan (section 1, "Color space"): the shader gets linear values and gives linear values back. A step
that the user reads as a level encodes at its start and decodes at its end. A step that is an amount of light stays
linear. The new code against the rule:

| Code | What it does | Rule | Verdict |
|---|---|---|---|
| `CMiXValueRead.ReadValue` | Luma, Red, Green, Blue, Hue, Saturation, Value, Lightness, CMYK, Max, Average, Length on the encoded color; OklabL from the linear color; Alpha as it is | a level the user compares with Low and High: 0.5 is mid grey | correct. Oklab takes linear input by definition, so OklabL is the one read that must not encode |
| `CMiXBandSelect.Band` with Low, High, Softness | compares the encoded value with the pins | a level | correct |
| `CMiXThreshold.Core` | `LookupGradient` gives the color of the strip; the result is that color times the alpha of the input | the strip holds colors | correct when the strip is an `_SRgb` texture, see below |
| `CMiXGradientLookup` | `SampleLevel` on the strip with a linear sampler; the lerp between two texels of the strip is in the decoded space | the lerp between two stops is perceptual (decision of 2026-12-01) | correct: the patch bakes the 256 texels from the stops in encoded space, so the stop to stop lerp is perceptual; the GPU lerp between two neighbour texels is 1/256 wide and invisible |
| `CMiXFilterBase.Shading` | `Blend(col, fx, 1, ComputeAlpha, BlendMode)` then `lerp(col, result, Mix)` | the light modes linear, the pivot and component modes encoded; Mix is a crossfade of light | correct: `CMiXBlendModes` encodes for the modes 12 and up except ColorDodge, Difference, Subtract, Divide, and decodes after; the Mix lerp stays linear, as Blender does |
| `CMiXColorSpaceMath.ToPerceptual` | `LinearToSRgbPrecise` of `max(c, 0)` | | correct: a negative channel gives NaN in the precise function; a value above 1 stays above 1 |
| `CMiXThreshold` Blur | `SampleLevel(LinearClamp, uv, blur)` on a mip of the input | a blur is light | correct: the mips of an sRGB texture are built from the decoded values |

Three things the shaders cannot do and the patch must do:

1. **The ramp strip on Input 2 must be `R8G8B8A8_UNorm_SRgb`** (or 16 bit float with linear values). The stops are
   sRGB hex colors from the Studio. Baked into a plain `_UNorm` texture, the shader reads the encoded values as linear,
   and every ramp color comes out too dark: a mid grey stop shows at 21 %. Baked into an `_SRgb` texture, the hardware
   decodes and the colors are right.
2. **A color pin** (the colors of a source, the Outside color of Mosaic, the colors of Keying) must arrive linear. VL
   treats an RGBA as sRGB and VL.Stride converts a color pin to linear when the device color space is linear. Check it
   once: a source with a 50 % grey pin, an `Info (Texture)` or a pipet on the output, the value must read 0.214 in a
   float texture and 128 in an sRGB texture.
3. **Every texture that enters a chain** is float or `_SRgb` (the table above). A video texture is the case to check.

Later steps that the rule decides now:

- Gamma wheel (ColorGrading): the pow runs on encoded values, as Resolve. Lift and Gain too.
- Levels, Contrast, Bias, Invert, Quantize, Dither, Posterize: on encoded values.
- Exposure, Blur, Convolution, Sharpen, Motion, Spread, Edge, NormalMap, the soft edge of a shape, the alpha
  antialias of Mosaic: linear.
- A displacement map, a normal map, a mask: `[DontConvertToLinearOnRead("Texture1")]`, and a neutral value of 128/255
  for an 8 bit map.

## 4. What follows for the new CMiX shaders

Decision of the owner, 2026-12-02: the old shaders and the VL.Addons shaders stay as they are. Every fix goes into the
new CMiX shader that replaces the old one (plan `texturefx-uber-plan.md`, phases 4 to 7). The findings above are the
acceptance list of each new shader: its step is done when the test patch shows none of them.

| New shader (plan step) | Replaces | Must not repeat |
|---|---|---|
| `CMiXMosaic` (Pixelate, LEDPanel) | A1, A3 | a sample off the texel centre; a cell corner instead of its centre; a lift of black; an alpha that changes |
| `CMiXEdge` | A2, B6 | a mip level from the composition size; a tap size from one axis; an unclamped lerp; an alpha forced to 1 |
| `CMiXQuantize` (Dither) | A4 | a limit above 1; a compare in linear where the user sets a threshold |
| `CMiXInvert`, `CMiXColorGrading` | A5, B11 | a second linearize; an invert of V or L in linear; a Factor that skips a channel |
| `CMiXDisplace` | A6 | a neutral value that is not the one an 8 bit map stores (128/255); a float map read without the decode |
| `CMiXSetAlpha`, `CMiXKeying` | A7, A8, A9 | a premultiplied output into a straight alpha composite; a mask read in linear; an HSL lightness as luma; a switch that is not in the order of the enum; an Invert default of true |
| `CMiXGlyph` (ASCII) | B1 | an index that reaches the glyph count; a lookup on a texel edge; a cell that is not 2:3 of the glyph; a normalize that gives more than 1 |
| `CMiXMotion` (Echo) | B2 | a map sample half a texel off the centre |
| `CMiXHalftone` (in Mosaic or Glyph) | B3 | a cell without the aspect; a division by a black value; a result without a clamp |
| `CMiXBlendModes` (done) and `CMiXBlend` (Blend, Pulse, GeometryFX) | B4, B5 | a pivot mode in linear (done: the encode branch); a division or a square root without a guard; a NaN kept by the alpha compositing |
| `CMiXBlur`, `CMiXShadow` | B7 | a mip chain or a border of the tile where the composition is meant |
| `CMiXTransform` | B9 | a `float2` times a `float4x4` |
| `CMiXGradient`, `CMiXNoise` | B10 | a pow or a lerp on a value out of 0 to 1 |
| Texturize, TexArrayBlend | B8, B12 | nothing: not used by the engine, they leave at the removal |

Two items stay outside the shaders:

- The HSCB difference (section 3) is a format question of the engine chain, for the owner to test. The new filters do
  not change it: a `CMiXFilterBase` filter also writes in the input format.
- The Blend card of a filter does nothing today for every filter but Pulse and GeometryFX. The new filters carry
  Mix and Blend Mode in the shader, so the card starts to work with each port. Nothing to do before.

`ShaderRuleTests` can keep part of the list: a rule per line of the table that a text check can see, for example no
`Sample(` without a level, no `ViewSize` outside `CompositionTexelIndex`, no `+ 0.5 / ViewSize`, a guard on every
division by a texture value. The rest is checked in the test patch, by the owner.
