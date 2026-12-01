# TextureFX uber shaders: report

Source: github.com/bj-rn/VL.Addons (267 of 268 `.sdsl` files read) and vvvv/VL.StandardLibs (VL.Stride.Runtime).
Nothing is built or tested. The merges come from the pins in the source.

## 1. The rule

An uber shader is one shader file, so one node. VL.Stride cannot hide a pin by an enum value (`ShaderMetadata.cs`), so:

- No enum value turns a pin off. An enum value changes how a pin works, never whether it works.
- An old shader becomes a preset: a set of pin values, not an enum value.
- An operation joins a chain only if it has a neutral value (Contrast 1, Twirl 0, Lift 0). Then all operations are always on, as in the primary wheels of DaVinci Resolve.
- A pin can be inert while another pin is at its neutral value: Pivot does nothing at Contrast 1. Resolve works the same way. This is allowed.
- A texture pin with no texture reads 0. The shared code treats a missing exposure texture as neutral. Mix has a constant default, so it needs no texture.

### The merge rule

The owner set this rule on 2026-11-30. A merge is allowed only when both hold:

- **The same result.** Every result that the old shader can make, the uber shader makes too, with pin values.
- **The same cost.** The uber shader is not slower than the old shader: no extra texture read, no extra pass. Extra math must be small, and a GPU timing in vvvv decides.

An old shader that fails one of the two keeps its own file.

Example of the rule, the Threshold shader:

```hlsl
int Read;                     // the Read list: Luma, R, G, B, A, Hue, Saturation, Value, Lightness, OklabL: every value reads all pins
compose ComputeFloat Low, High, Softness;
bool Invert;
[Color] float4 Inside, Outside;
// Threshold = Low 0.5, High 2, Softness 0.   Shadows = Low -1, High 0.33, Softness 0.15, BlendMode Multiply.

// The band: shared by Threshold and Keying. Low to High is fully selected. Softness grows outward, as in the Resolve qualifier.
float Band(float v, float low, float high, float soft)
{
    float rise = smoothstep(low - soft, low, v);
    float fall = 1 - smoothstep(high, high + soft, v);
    return low <= high ? rise * fall : max(rise, fall);   // Low above High wraps, for hue
}
```

### Pins that can show no change, but still work (allowed)

The pin runs. Another pin, or the image, makes its effect invisible. No enum value turns it off.

| Uber shader | Pin | No visible change while |
|---|---|---|
| every file | BlendMode | Mix is 0 |
| every file | Mix | the result equals the input |
| Threshold | Softness | no pixel value is near Low or High |
| Threshold | Gradient | the Blend Mode is Multiply and the gradient is black to white (a mask) |
| ColorGrading | Pivot | Contrast is 1 |
| ColorGrading | Hue, Saturation, Vibrance | the image is grey |
| ColorGrading | Lift, Gamma Color, Gain | the color is neutral grey |
| Mosaic | Rotation (shape) | Roundness is 1 and Aspect is 1 (a circle) |
| Mosaic | Star | Roundness is 1 |
| Mosaic | Outside | the shape fills the cell (Sides 4 on a square grid, 6 on a hex grid, Fill 1, Softness 0) |
| every file | Sample Mode | Transform is identity |
| Mosaic | Grid Rotation | the image is one flat color |
| Mosaic | Repeat | Pixelate is 1: each cell takes one color |
| Mosaic | Repeat Scale | Repeat is 0 |
| Mosaic | Mirror | Repeat is 0 and the shape is symmetric (a circle, a square) |
| Quantize | Smooth, Offset | Levels is very high |
| Warp_Radial | Center | twirl, magnify, polar and rings are all 0 |
| Displace | Midpoint, MapSmooth, Iterations | Amount is 0 |
| Warp_Wave | Shape, Frequency, Phase | Amplitude is 0 |
| Blur_Path | Center | zoom, spin and barrel are 0 |
| Blur_Path | Samples, Decay | every move is 0 |
| Blur | Reduce | Radius is 0 |
| Kuwahara, Sharpen, Edge | every pin | Radius or Amount is 0 |
| Keying | KeyColor | Low and High select nothing |
| SetAlpha | Read | Alpha From is not connected (it reads white) |
| Generators | Transform | the move is along the pattern (a horizontal Gradient moved up) |
| Mixers | every pin but Fader | Fader is 0 or 1 |

Low above High wraps the range: `m = Low <= High ? rise * fall : max(rise, fall)`. Hue Low 0.92, High 0.08 selects the reds. This works for every channel, so it needs no Hue Center or Width pin: those would do nothing on the other channels.

## 2. The uber shaders

How: Chain = operations with neutral values. Shared = every enum value reads the same pins. Presets = old shaders are pin values.

| Uber shader | Current shaders it makes | How |
|---|---|---|
| Threshold | Threshold, Pulse, Shadows, Midtones, Highlights, Keying_Luma, Keying_Channel (Channels A only) | Presets |
| GradientMap | GradientMap, Wave_Display, TriColor, Colorize, MapColor, Colorama | Presets: Read, Low, High, Cycles, Phase, Softness, one Gradient texture |
| Blend | Blend, Lerp | Shared |
| SetAlpha | SetAlpha, UnPremultiply, (new) Premultiply | Shared: Alpha From, Read, Alpha Blend, Invert, Premultiply exponent |
| Keying | Keying_Chroma, ThresholdDiscard | Shared: KeyColor, Luma Weight, Low, High, Softness |
| ColorGrading | ColorGrading, HSCB, Vibrance, Levels, Bias, Clamp, Invert (RGB only) | Chain: exposure, levels, lift gamma gain, contrast, hue, saturation, vibrance, invert |
| Quantize | Posterize, Quantize, Dither, NoiseDithering | Shared: Space and Dither enums, Levels, Smooth, Offset (moves both dither patterns) |
| ColorMatrix | ColorMatrix, TransformColor | Shared: Space enum, 4 rows |
| ConvertColor | ConvertColor, ConvertColorSpace (sRGB modes) | Shared: Conversion enum, no other pin |
| ToneMapping | ToneMapping_Reinhard, ToneMapping_Reinhard_Modified, ToneMapping_Exponential, ToneMapping_Logarithmic | Shared: Curve enum, Exposure, WhiteLevel, LuminanceSaturation. Reinhard is Modified with a high WhiteLevel |
| ToneMappingChannel | ToneMapping_Linear, ToneMapping_Filmic_ALU | Shared: Exposure, MaxValue |
| Mosaic | Tiles, Dots, Halftone (5 modes), LumaDots, ThermalPrinter, CrossStitch, Crochet, Hexagonize, OldGlass, Hatch_Line, Hatch_Square, Hatch_Dot, Hatch_Cross, Mosaic | Presets, no shape or grid enum. Grid: Size, Stagger, Row Height, Grid Rotation. Shape: Sides, Star, Roundness, Aspect, Rotation, Fill, Softness. Size By (the standard Read list) and Response. Outside color. Pixelate (1 one color per cell, 0 the color of each pixel) makes the Hatch shaders. Repeat, Repeat Scale and Mirror make the old Mosaic: each cell shows a copy of the image |
| Glyph | ASCII, Halftone (textured mode) | Shared: Atlas, Glyph Count, Cell Size, Colorize (0 gray, 1 cell color) |
| Transform | Transform, TransformSRT, Translate, Rotate, Scale, AddonCrop | Shared: SampleMode enum, one matrix |
| Warp_Radial | Twirl, Magnify, PolarToCartesian, Muffy | Chain around one Center: twirl, magnify, polar amount, rings |
| Displace | Displace, Displace_Normal, Displace_Height, DisplaceWarp, DistortFlow, DisplaceChannel, ShiftRGB, Anaglyph | Shared: Source enum (vector RG, luma radial, luma angle, luma gradient), Amount, Midpoint, MapSmooth, Iterations, Amount per channel |
| Warp_Wave | Wave_Warp, DistortSin | Shared: Shape enum, Frequency, Amplitude, Phase, Iterations |
| Blur | AddonBlurPass1, AddonBlurPass2, AddonBlurPass3, BlurNoMips, BlurMips, BlurMax_Pass0, BlurMax_Pass1, BlurMax_Pass2, Dilate, Erode | Shared: Pattern enum, Reduce enum (sum, max, min), Radius |
| Blur_Path | BlurDirectional_Pass0, BlurDirectional_Pass1, BlurRadialPass, Blur_Radial_3D, Glow_Radial, BarrelBlurChroma, BlurFlow_Pass0, BlurFlow_Pass1, Blur_Noise | Chain: each tap moves by direction, zoom, spin, barrel, flow map and noise, all neutral at 0. Samples, Center, Decay |
| Spread | CircleSpreadSampling, LinearSpreadSampling, RandomSpreadSampling | Shared: Pattern enum, Count, Center, Width, Phase (the seed for random). Factor of the circle needs a check |
| Edge | Edge, Charcoal | Shared: Method enum, Radius, Brightness, Contrast |
| Convolution | Convolution, HighPass | Shared: Kernel, Multiplier, Bias. HighPass = laplace, Bias 0.5, BlendMode Overlay |
| Sharpen | Sharpen, UnsharpMask | Shared: Amount, MinRadius, MaxRadius, Saturation, Gamma |
| NormalMap | NormalMap, NormalGlow | Shared: Method enum (3x3, mip pyramid), Radius, Depth |
| Kuwahara | Kuwahara, Kuwahara_Papari, Kuwahara_PolynomalWeighting | Shared: Sectors enum, Radius |
| Noise | Noise, Grain_Source | Shared: Type enum (8 and Grain), Scale, Offset, Z (the seed of Grain) |
| Fbm | Lava, BubbleNoise | Presets: Octaves 6 or 3 |
| Voronoi | Voronoi_Border, Voronoi_Dots, Voronoi_Inside, Voronoi (if it gains Time, Size, Fade) | Shared: Shape enum, Time, Size, Width, Fade |
| Grid | Square, Hex | Shared: Shape enum, CellCount, CellSize, Aspect |
| Gradient | Gradient, AddonHalo, AddonHalo_Gradient | Shared: Shape enum (linear, ring), Transform, Start, End |
| Rectangle | Rectangle_Glow, Pillow | Presets: Pillow = full frame, Round 0, soft edge |
| Wipe | Blind, Circle_Reveal, Dissolve | Shared: Fader, Softness, mask from a Generator |
| Mixer_Radial | Ripple, BandedSwirl | Shared: Center, Frequency, Amount, Speed |
| Mixer_Chromatic | FlyEye, Wave_Scrawler | Shared: Amount, Frequency, ColorSeparation |
| Mixer_Drip | DropFade, Leaking | Shared: NoiseTexture, Seed, DistortAmount, Amount, Up |

35 uber shaders make 126 current shaders.

### Keep their own file

These have pins that no other shader shares. Each one gets the common stages (section 3) and the shared color code.

- Color: PhotoFilm, SiftHSV, BackgroundSubtraction, ColorWaveShaper, Lomograph, ColorEncoder_LUTZ, Scanline, Hatch_FromTexture, ToneMapping_Logarithmic_Drago, ToneMapping_Filmic_U2.
- Mosaic family: Lego, LEDPanel, CRT.
- Warp: Mirror, Kaleidoscope, Droste, Tunnels, Undistort_OpenCV, CartesianToPolar, TransformColorChannel.
- Blur and kernel: BlurGlow, Cartoon, DropShadow, Emboss, Metallica, RemoveGrain, Frost, Kuwahara_Anisotropic (it needs the Tensor_Sobel pass).
- Generator: Liquish, Voronoise, Plasma, QuasiCrystal, Neurons, AddonMandelbrot, AddonElectricity, Gradient_Mesh, Checkerboard, Grain, AddonColor, TexCoord.
- Mixer: ColorDistance, Wave, Circle_Stretch, Slide, Morph, Blood, Dispersion_Blur, AngularFlow, VerticalFlow, Displace_Echo.

### Merge candidates, checked on 2026-11-30

Each old shader was read next to the uber shader it could join, then checked against the merge rule (section 1).

| Old shader | Into | Same result | Same cost | Verdict |
|---|---|---|---|---|
| Grain_Source | Noise | yes: the same hash code, with two colors | yes | **merged**: the noise type Grain. Seed becomes Z. |
| Grain | Noise | no: Grain bends its pattern by the brightness of the input | yes | keeps its own file. Its pins Amount and GreyScale do nothing today. |
| Checkerboard | Grid | yes, with a Checker pin | no: Grid searches 4 cells and draws a shape, Checkerboard does one test | keeps its own file |
| Mirror | Kaleidoscope | yes, at Divisions 1 | no: Kaleidoscope reads its mask texture twice, 3 reads for 1 | keeps its own file |
| Voronoise | Voronoi | yes, with Jitter, Blur and Cell Value pins | no: 25 hash reads for every Voronoi user, not 9 | keeps its own file |
| CartesianToPolar | WarpRadial | no: Squeeze and Lens have no match | about the same | keeps its own file |
| LEDPanel | Mosaic | no: the three sub-cells per LED are lost | not checked | keeps its own file |

### Approximate, not exact

These merges break the first half of the merge rule: a result of the old shader is lost or only close. Each one needs a decision: make it exact, or keep the old file.


- Shadows, Midtones and Highlights: the Threshold presets are close to the curve of ColorGradingOperations.
- Invert: only RGB invert. The HSV, HSL and CMYK invert modes go to ColorMatrix.
- ConvertColorSpace: the two custom gamma modes are dropped, because their Gamma pin works only in those modes.
- MapColor: the 2D lookups (Hue and Saturation, Hue and Value, Red Blue) are dropped. GradientMap reads one value.
- Colorize, LumaDots, ThermalPrinter, OldGlass, Hexagonize, Crochet: the merged math is close, not identical.

### Stays outside

Check of 2026-11-30: every TextureFX file of VL.Addons is named in this report, by its name or by its group (the passes of AdaptiveSharpen, AutoColor, Fluid, the Glow chain, GrowthFlow, HeightShadows, OpticalFlow). The files that are not nodes are left out: the Common helpers, the `...Base`, `...Operations` and `...Utils` mixins, SampleTextureArrayVector4, and the DrawFX and ShaderFX files.

Multi pass and simulation: Fluid, OpticalFlow, ReactionDiffusion, Wave_Iterate, the Glow chain, AutoColor, HeightShadows, GenerateShadowMap, LightMap, Perlin_Pass, Perlin_Blend, Feedback, Garbage, FrameDifference, GrowthFlow, Average, QueueTexture, RingBufferTexture, Exposure_Auto. One of a kind: Median, BlurPerfector, AdaptiveSharpen, CameraMotionBlur, Bump, DeBayer, Seamless, WarpTime, GlitchMPEG, LinearDepth, ColorDecoder_LUTZ, Tensor_Sobel. Not TextureFX: the DrawFX and ShaderFX files.

### Cost: open points

The merge rule also applies to the design of every uber file. Nothing is measured yet.

| Point | What happens | Fix to check |
|---|---|---|
| The common read | The base reads the input once for Mix and Blend. A color filter needs this read anyway. A warp or Mosaic reads the image a second time: the old Tiles reads once, the new Mosaic twice. | Skip the common read when Mix is 1 and Blend Mode is Normal: one test per pixel. |
| The chains | A chain runs all its steps, also at their neutral values. The Levels preset of ColorGrading runs the whole grade. | Math only, no texture read. A GPU timing decides if the cost is small. |
| The timing | No number exists yet. | A test patch times each old shader and its preset on a 4K texture. |

## 3. Common stages of every file

```hlsl
compose ComputeFloat4 Mix;                                  // default (1, 1, 1, 1)
float4 fx = Core(uv, src);
float4 b  = Blend(src, fx, 1, ComputeAlpha, BlendMode);    // BlendOperations, 41 modes
return lerp(src, b, Mix.Compute());                         // per pixel and per channel
```

The shader has one Mix pin. It is a weight for each pixel and each channel: 0 keeps the original, 1 takes the result. The owner chose this on 2026-11-30.

| Connected to Mix in the patch | Result |
|---|---|
| nothing | (1, 1, 1, 1): the full effect |
| (0, 0, 0, 1) | the alpha only |
| (0.5, 0.5, 0.5, 0.5) | half the effect |
| a texture, through a GPU<Vector4> sampler | a mask, per pixel and per channel |
| a texture × (1, 0, 0, 0) | a mask on the red only |

- One pin replaces Mask, Opacity and Write. The patch decides which value of a mask texture counts, so the shader needs no Mask channel choice.
- The CMiX card keeps three controls for the operator: Opacity (one amount, the mix knob of Nuke), Channels (four toggles R, G, B, A, the channels knob of Nuke) and Mask (a texture). The engine builds the one Mix value: `Mask × Opacity × Channels`. Mockup: `uber-channels.html`.
- Read is the input: one value from each pixel, chosen from the Read list. Channels is the output. The owner chose the name Read on 2026-11-30.
- "Where" comes from a Threshold or Keying file into Mix, as the mask input in Nuke.
- A generator has an Input too, transparent by default, so it can lay over an image.
- A file that makes a gray value (Threshold, generator, Edge, Hatch) has one Gradient texture pin for its colors, default black to white. A VL node builds the texture from 2, 3 or N colors, linear or spectral. The owner chose this on 2026-11-30.

- Transform and Sample Mode are common to every file (owner's choice, 2026-11-30). Transform moves, turns and scales the read of the input, inside the same pass: no Warp_Transform node and no extra sampling. In a generator it moves the pattern. Identity by default. Warp_Transform stays only as the file of Transform alone.

```hlsl
float2 uv  = mul(float3(streams.TexCoord, 1), (float3x3)Transform).xy;   // common, before the core
float4 src = SampleWithMode(Texture0, uv, SampleMode);                   // Point, Linear, BSpline, CatmullRom
```

Mockups: open `docs/ui-kit/mockups/uber-index.html`. Its menu opens the shared parts and each uber shader, with a preview for each preset.

## 3a. Enums that become pins

A choice that is a shape of one formula becomes a number. The user can then reach every value between the old choices.

| Uber shader | Enum today | Pins instead |
|---|---|---|
| Mosaic | Shape (Cell, Square, Circle, Line, Cross, Ellipse) | Sides, Star, Roundness, Aspect. Square = Sides 4. Circle = Roundness 1. Line = Sides 4, Aspect 8. Cross = Sides 4, Star 0.85, Rotation 0.125. Hex cell = Sides 6 |
| Mosaic | Grid (Square, Hex) | Stagger, Row Height. Hex = 0.5 and 0.866. Brick = 0.5 and 1 |
| Mosaic | Size By (Fixed, Max, Luma, Inverted luma) | Size By (the standard Read list) and Response: 1 by the channel, 0 fixed, -1 inverted |
| Mosaic | Hatch Pattern (Line, Grid, Dot, Cross) | the Mosaic shape pins, and Pixelate: 0 reads each pixel, as the Hatch shaders do |
| Glyph | Color (Cell, Gray) | Colorize, 0 to 1 |
| SetAlpha | Combine (Replace, Multiply, Add, Subtract, Min, Max) | Alpha Blend, the short AlphaBlend enum (section 3b). The full BlendMode is not used: on one channel many of its modes give the same result |
| SetAlpha | Output (Straight, Premultiply, Unpremultiply) and Power | Premultiply, an exponent: `rgb * pow(a, Premultiply)`. 1 premultiplies, 0 is straight, -1 unpremultiplies |
| Keying | Distance (luma, YUV, RGB) | Luma Weight: 0 compares the chroma only, 1 the luma only |
| Quantize | Rounding (Round, Floor, Ceil) | Bias: -0.5 floor, 0 round, 0.5 ceil |
| Quantize | Dither (Bayer, Noise) | Dither Noise: 0 Bayer, 1 noise, between a mix of both |
| Displace | Source (vector RG, luma radial, luma angle, gradient) | a chain: Vector, Radial, Angle and Gradient amounts, each 0 by default |
| Warp_Wave | Shape (sine, square, saw, triangle, noise) | Sharpness (sine to square), Skew (triangle to saw), Noise |
| Blur | Reduce (Average, Max, Min) | Reduce, a power mean: -1 min, 0 average, 1 max |
| Spread | Pattern (circle, line, random) | Curve (0 line, 1 circle) and Jitter (0 even, 1 random) |
| Kuwahara | Sectors (4 square, 8 radial) | Sectors (an integer) and Sharpness |
| Voronoi | Shape (border, dots, inside) | Edge: 0 the distance to the point, 1 the distance to the border |
| Generator Grid | Shape (square, hex) | Stagger, Row Height, as in Mosaic |
| Gradient | Shape (linear, ring) | Radial: 0 linear, 1 ring |
| Mixer_Radial, Mixer_Chromatic, Mixer_Drip | the two old shaders of each | one number between the two formulas |
| every file | Write (RGBA, RGB, R, G, B, A) | Mix, a float4 weight per channel and per pixel. RGB is (1, 1, 1, 0), alpha is (0, 0, 0, 1). The CMiX card shows it as Channels toggles and Opacity |

These enums stay, because their values are different data or different formulas with no number between them: Read, ColorSpace, BlendMode, SampleMode, the Convert conversions, the Noise types, the Edge methods, the ToneMap curves.

## 3b. Standard enums and pin names

Every file uses the same enum for the same idea, with the same values in the same order. The enums live in one C# file of the new library.

| Enum | Values | Replaces today |
|---|---|---|
| BlendMode | the 41 modes of `VL.Stride.Effects.Common.BlendMode` (reused, not copied) | the plain ints of the Spread shaders |
| Read | Luma, Red, Green, Blue, Alpha, Hue, Saturation, Value, Lightness, Cyan, Magenta, Yellow, Black, OklabL | `AdjustementWeight` (ColorGrading, 19), the int lists of SetAlpha (13), DisplaceChannel (15), Keying_Channel (6), Pulse, ValueMap |
| AlphaBlend | Normal, Multiply, Subtract, Screen, Add, Darken, Lighten, Difference. The names come from BlendMode. Only the modes that give a different result on one channel | the Combine ints of SetAlpha |
| ColorSpace | RGB, HSV, HSL, CMYK, Oklab | `TransformColorSpace`, `DisplaceColorSpace`, `Common.ColorSpace`: three enums for one idea |
| SampleMode | `VL.Stride.Shaders.ShaderFX.SampleMode` (reused) | `ResizeInterpolationType` |
| Orientation | `VL.Stride.Effects.Common.Orientation` (reused) | the Horizontal and isHorizontal bools of Gradient, Slide, Morph, Mixer_Drip |

Today 21 enum types are in use, and many shaders use a plain `int` with no `EnumType`, so the user sees a number.

| Standard pin | Meaning | Names today |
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

## 3c. Shared parts: SDSL mixins

An uber shader is three layers. Each layer is an SDSL mixin, and a file inherits the mixins it needs.

| Layer | What | Who |
|---|---|---|
| 1. Every file | `CMiXFilterBase`, `CMiXSourceBase` (generators, with `ScreenTile`) or `CMiXMixerBase`: Transform, Sample Mode, Blend Mode, Mix, Compute Alpha | all 35 |
| 2. Shared parts | the 10 mixins below | some files |
| 3. Own core | `Core(uv, src)`: the few lines that make this shader | one file |

| Shared mixin | Pins | Job | Files |
|---|---|---|---|
| ColorSpaceMath | none | sRGB encode and decode, Rec.709 luma, HSV, Oklab | 11 |
| GradientLookup | Gradient, Cycles, Phase | a value to a color | 9 |
| KernelReduce | Radius, Samples, Reduce | many reads, one result | 9 |
| NoiseHash | Seed, Time | random and noise | 9 |
| ValueRead | Read | one value from a pixel | 6 |
| PolarCoords | Center | an angle and a radius | 5 |
| FaderTwoInputs | Fader | two inputs, from A to B | 5 |
| ShapeDistance | Sides, Star, Roundness, Aspect, Rotation | a distance to a shape | 4 |
| LatticeCells | Size, Stagger, Row Height, Grid Rotation | a cell id and a cell uv | 4 |
| BandSelect | Low, High, Softness | a soft band of values | 3 |

The matrix of each file and its mixins is in `docs/ui-kit/mockups/uber-shared.html`.

The pins of a mixin show on the node. The library already does this: `TriColor_Internal_TextureFX` declares no pin, and its pins come from `TriColorOperations`. SDSL calls this mixin inheritance. A file can inherit several mixins.

```hlsl
shader CMiXThreshold_TextureFX : CMiXFilterBase, ValueRead, BandSelect, GradientLookup
{
    bool Invert;
    float4 Core(float2 uv, float4 src)
    {
        float m = Band(ReadValue(src));
        return LookupGradient(Invert ? 1 - m : m);
    }
};

shader CMiXGradientMap_TextureFX : CMiXFilterBase, ValueRead, GradientLookup
{
    compose ComputeFloat Low, High, Softness;
    float4 Core(float2 uv, float4 src)
    {
        float t = saturate((ReadValue(src) - Low.Compute()) / (High.Compute() - Low.Compute()));
        return LookupGradient(t, Softness.Compute());
    }
};
```

Limits:
- A file inherits a mixin once. A file that needs a part twice, for example two Read pins, uses `compose` for the second.
- The mixin names are proposals. They are new words in CMiX.

## 3d. Names

The owner chose these rules on 2026-11-30.

1. Keep the name of the old library when it is clear. An uber shader takes the best-known name of the old shaders it replaces: Threshold, GradientMap, SetAlpha, Keying, ColorGrading, ColorMatrix, ConvertColor, ToneMapping, ToneMappingChannel, Transform, Displace, NormalMap. Edge, Blur, Sharpen, Kuwahara, Noise, Voronoi, Gradient, Rectangle, Blend and Quantize keep their names.
2. Polish only the form: no underscore, PascalCase.
3. Change a name only when it is wrong: two meanings on one card, or a name that says something false.

| Today | New | Why |
|---|---|---|
| Mosaic: Sample (0 cell center, 1 each pixel) | Pixelate (1 one color per cell, 0 each pixel) | Sample Mode is on the same card |
| the mixin TapLoop, "Many reads" | KernelReduce, "Kernel" | the word of Nuke and TouchDesigner for Convolve |
| ColorGrading: Gamma in the wheels | Gamma Color | two pins named Gamma on one card |
| the working name Cell | Mosaic | the old Mosaic merges into it, so the name is free. The owner chose it on 2026-11-30 |

Open: Warp_Radial, Warp_Wave, Blur_Path, Spread and the Mixers need a name. No one old name covers the group.

## 3e. Tiling and the place in CMiX

The uber shaders go into `CMiX.Engine/shaders/TextureFX`, next to `Common/TileParams.sdsl` and `Common/ScreenTile.sdsl`. They carry CMiX as a prefix with no underscore: `CMiXThreshold_TextureFX.sdsl` is the node "CMiXThreshold". The owner chose this on 2026-11-30. A shader name must be unique and equals the file name, so the prefix lets the new files live next to the old `Noise_CMiX_TextureFX.sdsl` and the others. `CMiX_Noise_TextureFX` is not possible: vvvv reads the part after the underscore as the version, and the node would be "CMiX (Noise)". The bases are `CMiXFilterBase`, `CMiXSourceBase` and `CMiXMixerBase`. The shared mixins go into `Common/`. The rules of tiled rendering are in `Tiled-Rendering-Documentation.md` (section 3.4) and `CMiX.Engine/shaders/TextureFX/README.md`.

The rule, chosen by the owner on 2026-11-30:

- Every uber file is tile aware. A filter inherits `TileParams`. A generator inherits `ScreenTile`, listed last. Grids, centers, distances and hashes start from `CompositionTexelIndex`. A sample location goes back to tile UV with `CompositionToTileUV`. Sizes in texels come from `CompositionResolution`, never from `ViewSize`.
- A pin that cannot work on tiles stays, because CMiX also runs on one machine. The README marks it "single machine", as `TransformTexture_CMiX_ShaderFX` today.
- Each uber file gets a row in the README table: its category (G1 to G9) and its pad reach.

| Part | On tiles | Why |
|---|---|---|
| Transform on a generator | yes | a source computes any position of the composition |
| Transform on a filter: a move smaller than the pad | yes | a bounded gather, its reach is the move |
| Transform on a filter: rotation, scale, a large move | single machine | it reads pixels that another machine renders |
| Mosaic Repeat and Repeat Scale | single machine | each cell reads the center of the composition |
| Mosaic Mirror, Pixelate, the shapes | yes | the reach is half a cell |
| Kernel (KernelReduce) | yes | the reach is Radius |
| Mix as a mask texture | yes | the mask must be the same tile as the input |
| Gradient texture, glyph atlas | yes | a shared static texture |

Changes that this rule made to the sketches (done on 2026-11-30, in `docs/ui-kit/mockups/uber-code.js`):

- `CMiXFilterBase` inherits `TileParams`. The core gets `cuv`, the position in composition UV, and reads with `SampleComposition`, which converts back to tile UV. `CMiXSourceBase` adds `ScreenTile` for the generators.

- `ShapeDistance`, `LatticeCells`, `PolarCoords` and `NoiseHash` work in composition space. `Center` is a position in composition UV.
- `NoiseHash` hashes `CompositionTexelIndex` in a filter, and `TexCoord` in a source.
- The Mosaic core takes its cells from composition texels, not from `uv * ViewSize`.
- Samplers use Clamp, never Wrap or Mirror, on a tile input.

The current CMiX shaders do not change. The uber shaders are new files next to them. The owner chose this on 2026-11-30.

16 shaders of the CMiX folder are tile aware copies of old shaders that the uber library merges: Tiles, Halftone, ASCII, Edge, Dither, Displace, ShiftRGB, the three Blur passes, Noise, Voronoi_Border, Voronoi_Dots, Gradient, Checkerboard, SetAlpha. Their tile fixes go into the uber files. LEDPanel_CMiX keeps its own file.

The old files go only when the new ones work. Then the folder has one convention left: the prefix.

Open: the mixin names (`ValueRead`, `BandSelect`, `ColorSpaceMath` and the others) must not exist in VL.Stride or VL.Addons.Stride. Check this before the first file, or give them the prefix too.

Testing without CMiX: vvvv gamma loads the folder. A test patch per uber shader puts the old shader and the preset side by side, shows their difference and their frame time, and runs the tile tests of the README: identity, two overlapping tiles subtracted, the pad at zero, the mip alignment.

## 4. Color space

### Facts

- vvvv renders in Linear. The patch user cannot change it (`VLGame.cs` line 65).
- An sRGB texture (file, video, camera) is decoded to linear when the shader samples it. The output is encoded to sRGB when it is written.
- Color pins (`[Color]`, `ComputeColor`) arrive linear. ComputeColor also arrives premultiplied.
- `[DontConvertToLinearOnRead]` and `[DontConvertToSRgbOnWrite]` switch this per file, not per enum value.

### What is wrong today

About 60 shaders do perceptual math on linear values:

- Levels, Posterize and Threshold: 0.5 is not mid grey.
- GradientMap and TriColor: the lerp has a dark middle.
- Blend modes such as Overlay and Screen: they are defined on encoded values.
- HSV, HSL and CMYK math, keying ranges, and dot sizes by luma: all of them run on linear values.
- Two luma weights are mixed: Rec.601 and Rec.709.

Correct today: blurs, warps, kernels, tone mapping, most generators. Anaglyph and Displace_Height read their data map as color.

### Rule

1. The working space is linear: texture reads, color pins and output.
2. A perceptual stage (luma, HSV, levels, contrast, steps, dither, threshold, key, Photoshop blend modes, gradient lerp) encodes with `LinearToSRgbPrecise` at its start and decodes with `SRgbToLinearPrecise` at its end. Its color pins are encoded too.
3. Hue, color distance and gradient lerp can use Oklab.
4. One luma: Rec.709 weights.
5. A data input (displace map, height map, LUT, flow) is read raw with `DontConvertToLinearOnRead` on that pin.
6. The conversion functions live in one shared file (`AddonColorUtility`).

Reference: DaVinci Resolve Color Management.

## 5. Pins that do nothing today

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

## 6. Other bugs found

- HighPass `offset[8]` uses `step.x` for y.
- CartesianToPolar `Clamp` is inverted (`if (!Clamp) saturate`).
- AutoColor_Internal is a stub that returns red.
- Same code twice: ColorMap and VectorMap.
