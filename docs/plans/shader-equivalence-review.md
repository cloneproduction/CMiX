# Shader equivalence review

Review of 2026-12-04, from the code only: for every preset row of `CMiX.Engine/shaders/TextureFX/README.md`, the output
of the old node at its defaults against the output of the new file at the preset values, derived step by step. Six
reviewers, one per family. A verdict is SAME (equal up to float precision), NAMED (differs only by what the row says it
corrects) or UNNAMED (differs by something the row does not name: a wrong preset value, a missing sentence, or a bug in
the file). The SAME and NAMED rows are not listed: they hold. The UNNAMED rows are listed with their fix. "Preset" is a
value in the README row, "Row" is a sentence in the README, "File" is a change of the shader.

| Family | Rows | SAME | NAMED | UNNAMED | In the file |
|---|---|---|---|---|---|
| Color, waves 1 | 66 | 3 | 42 | 21 | 3 |
| Color, wave 4 | 14 | 0 | 10 | 4 | 1 |
| Cell and warp | 57 | 1 | 26 | 29 | 3 |
| Kernel | 39 | 2 | 25 | 10 | 2 |
| Sources | 26 | 1 | 13 | 12 | 1 |
| Mixers | 21 | 0 | 10 | 11 | 0 |

## 1. Fixes in the files

| File | What is wrong | Fix |
|---|---|---|
| `CMiXThreshold`, `CMiXGradientMap` | No `[WantsMips("Texture0")]`: the Blur pin reads a mip the node never asks for, so Blur does nothing. Soften reads mips of the strip | `[WantsMips("Texture0", "Ramp")]` or two attributes, as the factory takes them |
| `CMiXGradientLookup.Repeat` | returns 0 for every `t <= 0`, so a negative Phase does not wrap: t 0.3 with Phase -0.5 gives the first color, not 0.8 | return 0 only for `t == 0`; wrap a negative t |
| `CMiXSetAlpha` Premultiply | at alpha 0 the color is `rgb / 1e-6`, 1e6 times too bright; a blur spreads it | `w = 1` where `a <= 0` |
| `CMiXScanline` | `max(cos, 0) * max(cos, 0)` makes the cells where both waves are negative black; the old product was positive there, so half of the lit cells are gone | `Lines` returns `max(cos(2pi(x + sx)) * cos(2pi(y + sy)), 0)` |
| `CMiXDropShadow` | the shadow color is weighted by the coverage only, not by `Color.a`; a shadow color with alpha 0.5 is twice too bright, against the README | `src.rgb * src.a + color.rgb * shadowAlpha * (1 - src.a)` |
| `CMiXConvolution` HighPass | the high pass is linear, the Overlay of the Blend stage runs on encoded values with its pivot at encoded 0.5: the detail in the shadows is about 2.6 times stronger, and `max(c + Bias, 0)` clips the dark half before the Overlay | run the kernel on encoded values when Bias is not 0; clamp after the Blend, not before |
| `CMiXTunnels` Square and Cylinder | `around = atan2(y_up, x) / pi` wraps the input the other way than the old `atan2(y_down, x)`: the picture on the wall is mirrored. Fly matches | `around = atan2(-p.y, p.x) / pi + Offset`, Angle stays `-Rotation` |
| `CMiXKaleidoscope` | the fold points up, the old pointed down: the result is the old geometry mirrored vertically with the other half of the input, and for an odd Count the mirror lines turn by half a wedge. The old Iterations 5 at IterationZoom 0 did fold beyond 0.5 widths; the README claim "it did nothing" is wrong | File: an edge pin (default 0.5 * a) for the fold; Preset: Rotation `0.5 - Rotation_old`, CellOffset `(-a * (CS.x * (2 * co.x - 1) + 1), CS.y * (1 - 2 * co.y))` ((0, 1) at the defaults), Iterations the old value; Row: correct the claim |
| `CMiXMosaic` Outside alpha | outside the shape the alpha is 1 from the Outside pin where the old Halftone 0, 1, 3, Dots, ASCII and the textured halftone kept the cell alpha | File: Outside alpha from the cell, or the Outside pin (0, 0, 0, 0) per row and a sentence |
| `CMiXMosaic` Halftone 2 | the ramp starts at the radius, the old ramp was centred on the radius and grew with the dot; the old Softness pin has no mapping | File: Softness relative to the dot, or name it |
| `CMiXNoise` Kind Value | `ValueNoise3` fades its corners with a cubic curve, the old valueNoise with a quintic one | File: quintic `u` in `ValueNoise3`, or name it |
| `CMiXGradient` | the alpha ramps with `t^(g / 2.2)`, the old alpha with `t^g` | File: lerp the alpha at `pow(n, 2.2)`, or name it |

## 2. Preset values to change

| Row | What is wrong | Fix |
|---|---|---|
| Threshold | the old Smooth 0.02 is dropped; the alpha was 1, now strip alpha times input alpha | Softness 0.02; name the alpha |
| Pulse | the row is a new look; Center, SlopeWidth, CenterWidth, ChannelType have no mapping | Read Red, Low 0.5, High 1.5, Softness 1, ramp black to white; or mark the row New |
| Keying_Luma | the old ramp was linear luma 0.055 to 0.15 (encoded 0.26 to 0.42); the new edge is encoded 0.15 to 0.2 | Low 0.42, Softness 0.16 |
| Keying_Channel | the old default is an alpha key `smoothstep(0.2, 0.4, a)`, no Hue; AlphaBlur was a fraction of the mip chain | Read by the old Type (default Alpha), Low 0.4, High 2, Softness 0.2, Invert 0, Blur `AlphaBlur * log2(max size)`; name SourceAlpha |
| MapColor Luma | Start and End have no mapping | Low `-Start / End`, High `(1 - Start) / End` |
| SetAlpha | the old default Alpha Channel is Red, no old mode is Luma; the old Lightness was the max (Value) | Read follows the old Alpha Channel; Lightness becomes Value |
| UnPremultiply | the old Power is 0.5 (`rgb / sqrt(a)`) | Premultiply -0.5 |
| Keying_Chroma, Keying_Chroma_Blue | the old ramp ran from YUV 0.005 to 0.1 (Oklab 0.003 to 0.06); the preset removes everything up to 0.06, the key eats the subject | High 0.003, Softness 0.057; Key Color the linear value of the old ChromaKey (0.25, 0.82, 0.41) |
| ColorGrading | the Color C is dropped for Brightness, Contrast and Exposure; the old hue did not wrap | Brightness as Lift `s * C + 0.5` and Gain `(1 + s * C) / 2`; Contrast `(s + 1) * C.r - 1`; name the Exposure color drop and the hue wrap |
| SiftHSV | the old replacement colors were raw values shown as their sRGB encode | Match Color and Other Color at the sRGB encode of the old values; name NONMatch as dropped |
| Lomograph | fixed values; the VL.Stride defaults are 0.1, 0.25, 0.1, 0.6, 0.5, 0.5 and Effect 1 | each pin takes the value of the old node |
| HatchFromTexture | the old Color 0.5 was raw, shown as 0.735 | Color at the sRGB encode of the old Color |
| ConvertColorSpace | Gamma fixed at 2.2 | Gamma the Gamma of the old node |
| Tiles, Mosaic, OldGlass | a cell taller than wide shows bands of Outside; OldGlass has Steps + 1 cells per axis | Fill `max(1, Row Height)`; OldGlass Size `R.x / (Steps.x + 1)`, Row Height `(R.y / (Steps.y + 1)) / Size` |
| Mosaic (Mirror) | the old Mirror put a cell edge at the composition centre | name it |
| Dots | PixelSize.y, Smooth and the Scale on the dot size have no mapping | Row Height `PixelSize.y / PixelSize.x`, Fill `0.96 * Scale.y` |
| Halftone 4 | ShapeAspect 16 makes a dark cell a short dash; the old bar filled the cell height | ShapeAspect 1000 |
| Crochet | the old noise moved the ellipse per pixel and shifted each row | Jitter 0; name the row shift |
| Hexagonize | CellSize.y has no mapping | Row Height `0.866 * CellSize.y / CellSize.x` |
| Hatch_Line | Threshold has no mapping, BackgroundColor fixed to white | Fill `Threshold / Thickness`, Outside BackgroundColor |
| Hatch_Dot | Threshold has no mapping | name it, or set it with Fill |
| Hatch_Square | the old r2d takes radians: the row turns 0.5 rad into a half turn; Size 8 replaces Thickness; Threshold has no mapping | Grid Rotation and Shape Rotation `Rotation / (2 pi)` |
| ASCII | GridSize has no mapping (old cell `2 * CharacterSize * (1 - GridSize)`); floor in place of round moves the index half a step | Size `2 * CharacterSize.y * (1 - GridSize)` |
| Displace_Normal, DistortFlow | x moves a times less than the old node | name the aspect as the Displace row does |
| DisplaceChannel H, S, V, L, Black, C, M, Y | the alpha comes from the moved read; the old kept the input alpha | Mix (1, 1, 1, 0), Compute Alpha off |
| Wave_Warp Sine, Triangle, Square, Saw, Noise | x moves a times less; the old wave started at v = H, not at the centre; Triangle a quarter cycle off, Square and Saw half a cycle off; Noise was in [-H, 0] on both axes | Amplitude `a * H` (Sine) or `a * H / 2`; Phase `-(T + k * (0.5 - H)) / (2 pi)` with k `lerp(0.5, 45, W)` for Sine, `-(T + k1 * (0.5 - H)) - 0.25` for Triangle, `+ 0.5` for Square and Saw with k1 `lerp(1, 45, W)`; name the shift and the diagonal of Noise |
| DistortSin | the x amplitude is a times smaller; the old Phase (0.5, 0.5 rad) has no mapping; the waves start at the centre | Phase `-(Phase.x + 0.5 * sz) / (2 pi)`; name the x amplitude |
| AddonBlur | the preset copies pass 1 only; the chain sigma is about 2.7 times larger | Radius `2.6 * 2^(S * L)`, Mip `S * L - 1` |
| BlurNoMips | Softness 1 gives 0.36 of the old variance | Radius `3.1 * 2^(S * L)` with Softness 1, or `2.2 * 2^(S * L)` with Softness 0 |
| BlurMax | the reach is the reach of pass 0 only | Radius `0.93 * (2 * 2^(W * L) + 2^(0.75 * W * L))` |
| Dilate, Erode | the old Shape pin (Box) has no mapping | name it as dropped |
| Blur_Radial_3D | Spread 0 puts the taps half a step too far | Spread `0.5 / Samples` |
| Glow_Radial | the Mix weight is one Decay factor too low | Mix `0.4 * Weight * (1 - Decay^32) / (1 - Decay) * Color.rgb` |
| UnsharpMask | the old divided the detail by `1 + c`; Shape fixed at 0.5; MinRadius and MaxRadius have no mapping | Shape the old Shape; name `/ (1 + c)` and the two radii |
| NormalGlow | 8 tap Sobel against 2 taps per axis; the old y slope times sqrt(aspect); the old stored `slope * dd + 0.5` | name these |
| DropShadow | the Softness 1 disk makes the blur 0.75 of the old width | Radius 1.4 times larger |
| Metallica | the README says the x slope was scaled by sqrt(aspect); it was the y slope | correct the axis |
| BarrelBlurChroma | Distort fixed at 0.15 | Distort the Distort of the old node |
| Blur_Noise | the old 1.7 also multiplied the relief | Emboss 0.5 |
| Noise | the old Offset was in UV before Scale; the new random pattern is not named | Offset `old Offset * Scale`; name the hash |
| Voronoi_Border, Voronoi_Dots | the old edge was a smoothstep, the new a linear ramp; the old points moved over the whole cell on ellipses | name it, or a smoothstep after Bias in the file |
| Voronoi_Inside | the colors are inverted | ColorA the old ColorB, ColorB the old ColorA |
| Voronoi (Chebyshev) | no row | add: Metric Chebyshev, Output Border |
| Square | the old alpha was SquareColor.a everywhere | name it |
| Hex | no color mapping; Softness 1 not named | the colors (ColorA CellColor, ColorB BackgroundColor), Softness 0 |
| AddonHalo | Gamma `(1 - g) / g` gives a darker falloff | Gamma `2.2 * (1 - g) / g` |
| AddonHalo_Gradient | InnerRadius and Spectral have no mapping | bake them into the strip, as AddonHalo |
| BubbleNoise | Bias holds only at Contrast 2; the old octave amplitude was 2.2 against 1.155 | Contrast 3.33, Bias `c / 2 + (Contrast - 1) / 2` |
| Checkerboard | at an odd CellCount the board moves by half a cell | name it |
| QuasiCrystal | at N 5 the sum of i is even, so the color swap inverts the picture | keep ColorA and ColorB; swap only when `N (N - 1) / 2` is odd |
| Gradient, Voronoise, Plasma, Checkerboard | the old Transform turned with no aspect | name it |
| BubbleNoise, Hex, QuasiCrystal | the old `[DontConvertToSRgbOnWrite]` is gone | name it; a live check shows whether it changed the old output |
| Mandelbrot | the scale and the turn of the old Transform have no mapping | name it |
| Blend | GrainMerge changes from `c0 - c1 - 0.5` to `c0 + c1 - 0.5`; with Compute Alpha off the old returned the raw mode result | name both |
| Blind | Count is an int, a fractional LineAmount is lost; LineAmount 0 showed B everywhere | name it, or map LineAmount 0 to Kind Mask with Mask 0 |
| Circle_Reveal | the old edge was linear, the new a smoothstep; one circle per tile became one per composition | name it |
| BandedSwirl | the swirl turns the other way | Twist `-Twist / (2 pi)` |
| FlyEye | the old Size pin (the move amplitude) has no mapping | Zoom `20 * Size` |
| DropFade | the wipe runs the wrong way; the old crossfade by Fader over the whole picture is gone; RandomSeed has no mapping | Angle 0.25, or -0.25 when Up; name the lost fade and the Seed |
| Wave (mixer) Horizontal | the old move was D tile widths, the new D heights: 3.2 times too small on 16:9 | Amplitude `-a * Deform` |
| Circle_Stretch | the row gives a wrong reason for the disk; the old ring stopped short of the edge | row text |
| Morph | the old neutral was linear 0.5 (encoded 0.735), the new encoded 0.5 | name it |
| AngularFlow | the old x step was a times the new one; the old compared the linear map with 0.5 | name it |
| ThresholdDiscard | the old Discard was a raw value compared with the linear color; Key Color arrives linear | Key Color the sRGB encode of Discard |

## 3. Rows that need a sentence only

Shadows, Midtones, Highlights (the iLerp saturation push and the alpha); Wave_Display, Colorama, Colorize, TriColor,
MapColor Red, Green, Blue, Wave_Display ("on encoded values"); TriColor (SingleChannel and ClampColor dropped); HSCB
(Exposure before the contrast); NoiseDithering (the old output was not quantized); ColorMatrix (the Factor rule lerps the
component in HSV, HSL, CMYK and Hue); Halftone 0, 1, 3, ASCII_Gray, Halftone_Textured (the alpha, see section 1);
BlurRadialPass (Spread `0.75 - 0.5 / Samples`); Samples and Aspect pin gaps of the Motion rows; Sharpen (the Gamma pin).

## 4. Still open after the fixes

The review is on paper. It cannot see a compile error, a sampler detail or the order of the texels in a mip. The
compile in vvvv and the side by side of the CMiX set (patch step P5) stay the proof.
